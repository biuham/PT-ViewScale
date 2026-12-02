namespace PTViewScale.FocusMode;

using System.Runtime.InteropServices;
using Microsoft.Win32;
using PTViewScale.WindowInspection;

internal sealed class FocusModeSession : IDisposable
{
    const uint EventSystemForeground = 0x0003;
    const uint EventSystemMinimizeStart = 0x0016;
    const uint EventObjectDestroy = 0x8001;
    const uint EventObjectLocationChange = 0x800B;
    const uint WinEventOutOfContext = 0x0000;
    const uint WmQuit = 0x0012;
    const uint PmRemove = 0x0001;
    const uint QsAllInput = 0x04FF;
    const uint WaitObject0 = 0x00000000;
    const uint WaitTimeout = 0x00000102;
    const uint MonitorPollIntervalMs = 250;
    const int ArmingDurationSeconds = 5;

    delegate void WinEventDelegate(
        nint hWinEventHook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    [StructLayout(LayoutKind.Sequential)]
    struct MSG
    {
        public nint hwnd;
        public uint message;
        public nuint wParam;
        public nint lParam;
        public uint time;
        public int ptX;
        public int ptY;
    }

    [DllImport("user32.dll")]
    static extern nint SetWinEventHook(
        uint eventMin,
        uint eventMax,
        nint hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwFlags);

    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hWinEventHook);

    [DllImport("user32.dll")]
    static extern bool PeekMessage(out MSG lpMsg, nint hWnd, uint wMsgFilterMin, uint wMsgFilterMax, uint wRemoveMsg);

    [DllImport("user32.dll")]
    static extern bool TranslateMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    static extern nint DispatchMessage(ref MSG lpMsg);

    [DllImport("user32.dll")]
    static extern bool PostThreadMessage(uint idThread, uint msg, nuint wParam, nint lParam);

    [DllImport("user32.dll")]
    static extern uint MsgWaitForMultipleObjects(uint nCount, nint[] pHandles, bool bWaitAll, uint dwMilliseconds, uint dwWakeMask);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    readonly object _sync = new();
    readonly IWindowInspectionService _inspectionService;
    readonly ICursorConfinementBackend _backend;
    readonly bool _enableWatchdog;

    bool _disposed;
    bool _enabled;
    FocusConfinementMode _confinementMode = FocusConfinementMode.LockToGame;
    FocusTargetRequest? _target;
    bool _frameHoldActive;
    bool _displayTransitionActive;
    bool _modeTransitionActive;

    FocusModeStatus _status;
    long _sessionEpoch;
    string? _activeSessionToken;
    nint _activeHwnd;
    uint _activePid;
    string? _activeStartTimeUtc;
    string? _activeClassName;
    string? _activeMonitorKey;
    uint? _activeDpi;
    ScreenRect? _activeClipRect;
    ScreenRect? _activeWindowBounds;
    DateTimeOffset _armingDeadlineUtc;

    CursorRecoveryWatchdog? _watchdog;
    Thread? _monitorThread;
    uint _monitorThreadId;
    ManualResetEventSlim? _monitorStopSignal;
    bool _systemEventsSubscribed;

    internal event EventHandler<FocusModeStatus>? StatusChanged;

    internal FocusModeSession(
        IWindowInspectionService inspectionService,
        ICursorConfinementBackend? confinementBackend = null,
        bool enableWatchdog = true)
    {
        _inspectionService = inspectionService ?? throw new ArgumentNullException(nameof(inspectionService));
        _backend = confinementBackend ?? new Win32CursorConfinementBackend();
        _enableWatchdog = enableWatchdog;

        _status = BuildStatus(
            FocusModeState.Disabled,
            "disabled");
    }

    internal FocusModeStatus CurrentStatus
    {
        get
        {
            lock (_sync)
            {
                return _status;
            }
        }
    }

    internal void SetEnabled(bool enabled)
    {
        FocusModeStatus? toPublish = null;
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed || _enabled == enabled)
                return;

            _enabled = enabled;
            if (!enabled)
            {
                if (_status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming)
                {
                    // Release synchronously below outside lock? We can release clip immediately here.
                    ReleaseLockedCore("disabled", forceSystemRelease: false, out watchdogToStop, out tokenToStop, out needMonitorStop);
                }
                toPublish = BuildStatus(FocusModeState.Disabled, "disabled");
                _status = toPublish;
            }
            else
            {
                toPublish = EvaluateReadinessLocked();
                _status = toPublish;
            }
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
        if (toPublish is not null)
            PublishStatus(toPublish);
    }

    internal void SetConfinementMode(FocusConfinementMode mode)
    {
        FocusModeStatus? toPublish = null;
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed || _confinementMode == mode)
                return;

            _confinementMode = mode;
            if (_status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming)
            {
                ReleaseLockedCore("ModeTransitionActive", forceSystemRelease: false, out watchdogToStop, out tokenToStop, out needMonitorStop);
            }

            toPublish = _enabled
                ? EvaluateReadinessLocked()
                : BuildStatus(FocusModeState.Disabled, "disabled");
            _status = toPublish;
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
        if (toPublish is not null)
            PublishStatus(toPublish);
    }

    internal void SetTarget(FocusTargetRequest? target)
    {
        FocusModeStatus? toPublish = null;
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed) return;

            bool targetChanged = _target?.Hwnd != target?.Hwnd
                || _target?.GameKind != target?.GameKind
                || _target?.AllowCustomGame != target?.AllowCustomGame;

            _target = target;
            if (!targetChanged)
                return;

            if (_status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming)
            {
                ReleaseLockedCore("IdentityChanged", forceSystemRelease: false, out watchdogToStop, out tokenToStop, out needMonitorStop);
            }

            toPublish = _enabled
                ? EvaluateReadinessLocked()
                : BuildStatus(FocusModeState.Disabled, "disabled");
            _status = toPublish;
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
        if (toPublish is not null)
            PublishStatus(toPublish);
    }

    internal void UpdateTransitionFlags(
        bool? frameHoldActive = null,
        bool? displayTransitionActive = null,
        bool? modeTransitionActive = null)
    {
        FocusModeStatus? toPublish = null;
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed) return;

            if (frameHoldActive.HasValue) _frameHoldActive = frameHoldActive.Value;
            if (displayTransitionActive.HasValue) _displayTransitionActive = displayTransitionActive.Value;
            if (modeTransitionActive.HasValue) _modeTransitionActive = modeTransitionActive.Value;

            if ((_frameHoldActive || _displayTransitionActive || _modeTransitionActive)
                && _status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming)
            {
                string reason = _frameHoldActive
                    ? "FrameHoldTransition"
                    : _displayTransitionActive ? "DisplayModeTransition" : "ModeTransitionActive";
                ReleaseLockedCore(reason, forceSystemRelease: false, out watchdogToStop, out tokenToStop, out needMonitorStop);
                toPublish = _status;
            }
            else if (_status.State is FocusModeState.Ready or FocusModeState.Unavailable)
            {
                var next = _enabled ? EvaluateReadinessLocked() : BuildStatus(FocusModeState.Disabled, "disabled");
                if (next != _status)
                {
                    _status = next;
                    toPublish = next;
                }
            }
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
        if (toPublish is not null)
            PublishStatus(toPublish);
    }

    internal void RefreshEligibility()
    {
        FocusModeStatus? toPublish = null;
        lock (_sync)
        {
            if (_disposed) return;
            if (_status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming or FocusModeState.Releasing)
                return;

            var next = _enabled ? EvaluateReadinessLocked() : BuildStatus(FocusModeState.Disabled, "disabled");
            if (next != _status)
            {
                _status = next;
                toPublish = next;
            }
        }

        if (toPublish is not null)
            PublishStatus(toPublish);
    }

    internal FocusModeStatus Activate()
    {
        FocusTargetRequest? target;
        FocusConfinementMode mode;
        long epoch;
        FocusModeStatus? immediateFailure = null;

        lock (_sync)
        {
            if (_disposed)
                return _status;

            if (_status.State is FocusModeState.Locked or FocusModeState.Activating)
                return _status;

            if (!_enabled)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Disabled, "disabled");
            }
            else if (_confinementMode == FocusConfinementMode.FreeCursor)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Ready, "free_cursor");
            }
            else if (_frameHoldActive)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Unavailable, "FrameHoldActive");
            }
            else if (_displayTransitionActive)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Unavailable, "DisplayModeTransition");
            }
            else if (_modeTransitionActive)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Unavailable, "ModeTransitionActive");
            }
            else if (_target is null || _target.Hwnd == 0)
            {
                immediateFailure = SetStatusLocked(FocusModeState.Unavailable, "TargetNotFound");
            }
            else if (!IsGameSupported(_target))
            {
                immediateFailure = SetStatusLocked(FocusModeState.Unavailable, "UnsupportedGame");
            }

            if (immediateFailure is not null)
            {
                target = null;
                mode = _confinementMode;
                epoch = _sessionEpoch;
            }
            else
            {
                target = _target!;
                mode = _confinementMode;
                epoch = ++_sessionEpoch;
            }
        }

        if (immediateFailure is not null)
        {
            PublishStatus(immediateFailure);
            return immediateFailure;
        }

        // Capture snapshot outside lock to avoid blocking on Win32 inspection calls.
        WindowSnapshot snapshot = _inspectionService.CaptureSnapshot(target!.Hwnd, target.GameKind);
        if (!ValidateSnapshotForActivation(snapshot, target, mode, out string? failReason, out ScreenRect? targetRect))
        {
            FocusModeStatus failStatus;
            lock (_sync)
            {
                if (_sessionEpoch != epoch || _disposed)
                    return _status;
                failStatus = SetStatusLocked(FocusModeState.Unavailable, failReason!, snapshot);
            }
            PublishStatus(failStatus);
            return failStatus;
        }

        if (!snapshot.State.IsForeground)
        {
            FocusModeStatus armingStatus;
            lock (_sync)
            {
                if (_sessionEpoch != epoch || _disposed)
                    return _status;

                _armingDeadlineUtc = DateTimeOffset.UtcNow.AddSeconds(ArmingDurationSeconds);
                _activeHwnd = snapshot.Identity.Hwnd;
                _activePid = snapshot.Identity.ProcessId;
                _activeStartTimeUtc = snapshot.Identity.ProcessStartTimeUtc;
                _activeClassName = snapshot.Identity.WindowClass;

                armingStatus = BuildStatus(
                    FocusModeState.Arming,
                    "arming",
                    snapshot,
                    armingSecondsRemaining: ArmingDurationSeconds);
                _status = armingStatus;
                EnsureMonitoringStartedLocked(snapshot.Identity.ProcessId, epoch);
            }

            PublishStatus(armingStatus);
            return armingStatus;
        }

        return CompleteActivation(snapshot, targetRect!.Value, epoch);
    }

    internal FocusModeStatus Toggle()
    {
        FocusModeState state;
        lock (_sync)
        {
            state = _status.State;
        }

        return state is FocusModeState.Locked or FocusModeState.Arming or FocusModeState.Activating
            ? Release("manual_release")
            : Activate();
    }

    internal FocusModeStatus Release(string reasonCode = "manual_release") =>
        ReleaseCore(reasonCode, forceSystemRelease: false);

    internal FocusModeStatus ReleaseForTransition(string reasonCode) =>
        ReleaseCore(string.IsNullOrWhiteSpace(reasonCode) ? "ModeTransitionActive" : reasonCode, forceSystemRelease: false);

    internal FocusModeStatus EmergencyRelease(bool forceSystemRelease = false) =>
        ReleaseCore("EmergencyRelease", forceSystemRelease);

    public void Dispose()
    {
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _sessionEpoch++;
            if (_status.State is FocusModeState.Locked or FocusModeState.Activating or FocusModeState.Arming)
            {
                ReleaseLockedCore("disabled", forceSystemRelease: false, out watchdogToStop, out tokenToStop, out needMonitorStop);
            }
            else
            {
                UnsubscribeSystemEventsLocked();
                needMonitorStop = SignalMonitorStopLocked();
            }
            _status = BuildStatus(FocusModeState.Disabled, "disabled");
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
    }

    FocusModeStatus CompleteActivation(WindowSnapshot snapshot, ScreenRect targetRect, long epoch)
    {
        ScreenRect? currentClip = _backend.GetCurrentClip();
        ScreenRect virtualDesktop = _inspectionService.GetVirtualDesktopBounds();
        if (CursorConfinementService.IsExternalClipPresent(currentClip, virtualDesktop, ourActiveClip: null))
        {
            FocusModeStatus conflictStatus;
            lock (_sync)
            {
                if (_sessionEpoch != epoch || _disposed)
                    return _status;
                conflictStatus = SetStatusLocked(
                    FocusModeState.Unavailable,
                    "CursorAlreadyConfined",
                    snapshot,
                    externalConflict: true);
            }
            PublishStatus(conflictStatus);
            return conflictStatus;
        }

        string sessionToken = Guid.NewGuid().ToString("N");
        FocusModeStatus activatingStatus;
        lock (_sync)
        {
            if (_sessionEpoch != epoch || _disposed)
                return _status;

            activatingStatus = BuildStatus(
                FocusModeState.Activating,
                "activating",
                snapshot,
                sessionToken: sessionToken);
            _status = activatingStatus;
        }
        PublishStatus(activatingStatus);

        CursorRecoveryWatchdog? newWatchdog = null;
        if (_enableWatchdog)
        {
            newWatchdog = new CursorRecoveryWatchdog();
            if (!newWatchdog.StartAndArm(sessionToken, targetRect, OnWatchdogUnexpectedExit))
            {
                newWatchdog.Dispose();
                FocusModeStatus errStatus;
                lock (_sync)
                {
                    if (_sessionEpoch != epoch || _disposed)
                        return _status;
                    errStatus = SetStatusLocked(FocusModeState.Error, "WatchdogFailed", snapshot);
                }
                PublishStatus(errStatus);
                return errStatus;
            }
        }

        // Re-verify target identity and foreground right before ClipCursor.
        if (!_inspectionService.VerifyTargetIdentity(
                snapshot.Identity.Hwnd,
                snapshot.Identity.ProcessId,
                snapshot.Identity.ProcessStartTimeUtc,
                snapshot.Identity.WindowClass))
        {
            newWatchdog?.ReleaseAndStop(sessionToken);
            newWatchdog?.Dispose();
            FocusModeStatus idStatus;
            lock (_sync)
            {
                if (_sessionEpoch != epoch || _disposed)
                    return _status;
                idStatus = SetStatusLocked(FocusModeState.Suspended, "IdentityChanged", snapshot);
            }
            PublishStatus(idStatus);
            return idStatus;
        }

        if (!_backend.ApplyClip(targetRect))
        {
            newWatchdog?.ReleaseAndStop(sessionToken);
            newWatchdog?.Dispose();
            FocusModeStatus clipErrStatus;
            lock (_sync)
            {
                if (_sessionEpoch != epoch || _disposed)
                    return _status;
                clipErrStatus = SetStatusLocked(FocusModeState.Error, "ClipFailed", snapshot);
            }
            PublishStatus(clipErrStatus);
            return clipErrStatus;
        }

        newWatchdog?.NotifyActive(sessionToken, targetRect);

        FocusModeStatus lockedStatus;
        lock (_sync)
        {
            if (_sessionEpoch != epoch || _disposed)
            {
                // Session was cancelled/released concurrently while activating; undo clip immediately.
                _backend.ReleaseClip();
                newWatchdog?.ReleaseAndStop(sessionToken);
                newWatchdog?.Dispose();
                return _status;
            }

            _watchdog = newWatchdog;
            _activeSessionToken = sessionToken;
            _activeHwnd = snapshot.Identity.Hwnd;
            _activePid = snapshot.Identity.ProcessId;
            _activeStartTimeUtc = snapshot.Identity.ProcessStartTimeUtc;
            _activeClassName = snapshot.Identity.WindowClass;
            _activeMonitorKey = snapshot.Monitor.StableKey ?? snapshot.Monitor.DeviceName;
            _activeDpi = snapshot.Monitor.Dpi;
            _activeClipRect = targetRect;
            _activeWindowBounds = snapshot.Geometry.OuterBounds;

            lockedStatus = BuildStatus(
                FocusModeState.Locked,
                "locked",
                snapshot,
                activeClipRect: targetRect,
                sessionToken: sessionToken);
            _status = lockedStatus;

            EnsureMonitoringStartedLocked(snapshot.Identity.ProcessId, epoch);
        }

        PublishStatus(lockedStatus);
        return lockedStatus;
    }

    FocusModeStatus ReleaseCore(string reasonCode, bool forceSystemRelease)
    {
        FocusModeStatus finalStatus;
        CursorRecoveryWatchdog? watchdogToStop = null;
        string? tokenToStop = null;
        bool needMonitorStop = false;

        lock (_sync)
        {
            if (_disposed)
                return _status;

            bool isActiveOrArming = _status.State is FocusModeState.Locked
                or FocusModeState.Activating
                or FocusModeState.Arming;

            if (!isActiveOrArming && !forceSystemRelease)
                return _status;

            ReleaseLockedCore(reasonCode, forceSystemRelease, out watchdogToStop, out tokenToStop, out needMonitorStop);
            finalStatus = _status;
        }

        CleanupAfterRelease(watchdogToStop, tokenToStop, needMonitorStop);
        PublishStatus(finalStatus);
        return finalStatus;
    }

    void ReleaseLockedCore(
        string reasonCode,
        bool forceSystemRelease,
        out CursorRecoveryWatchdog? watchdogToStop,
        out string? tokenToStop,
        out bool needMonitorStop)
    {
        _sessionEpoch++;
        bool wasLocked = _status.State == FocusModeState.Locked;

        watchdogToStop = _watchdog;
        tokenToStop = _activeSessionToken;
        _watchdog = null;
        _activeSessionToken = null;
        _activeHwnd = 0;
        _activePid = 0;
        _activeStartTimeUtc = null;
        _activeClassName = null;
        _activeMonitorKey = null;
        _activeDpi = null;
        _activeClipRect = null;
        _activeWindowBounds = null;

        UnsubscribeSystemEventsLocked();
        needMonitorStop = SignalMonitorStopLocked();

        bool releaseOk = true;
        if (!string.Equals(reasonCode, "ExternalClipConflict", StringComparison.Ordinal))
        {
            if (wasLocked || forceSystemRelease)
                releaseOk = _backend.ReleaseClip();
        }

        FocusModeState nextState;
        string finalReason = reasonCode;
        if (!releaseOk)
        {
            nextState = FocusModeState.Error;
            finalReason = "ReleaseFailed";
        }
        else if (!_enabled)
        {
            nextState = FocusModeState.Disabled;
            finalReason = "disabled";
        }
        else if (reasonCode is "InvalidWindow" or "TargetNotFound" or "IdentityChanged")
        {
            nextState = FocusModeState.Unavailable;
        }
        else if (reasonCode is "WatchdogExited")
        {
            nextState = FocusModeState.Error;
        }
        else if (reasonCode is "ArmingTimeout" or "manual_release" or "manual_button" or "tray_release" or "inspector_opened")
        {
            nextState = FocusModeState.Ready;
        }
        else
        {
            nextState = FocusModeState.Suspended;
        }

        _status = BuildStatus(
            nextState,
            finalReason,
            externalConflict: string.Equals(reasonCode, "ExternalClipConflict", StringComparison.Ordinal));
    }

    void CleanupAfterRelease(CursorRecoveryWatchdog? watchdogToStop, string? tokenToStop, bool needMonitorStop)
    {
        if (watchdogToStop is not null)
        {
            try
            {
                watchdogToStop.ReleaseAndStop(tokenToStop ?? string.Empty);
                watchdogToStop.Dispose();
            }
            catch { }
        }

        if (needMonitorStop)
            StopMonitorThreadOutsideLock();
    }

    FocusModeStatus EvaluateReadinessLocked()
    {
        if (!_enabled)
            return BuildStatus(FocusModeState.Disabled, "disabled");

        if (_confinementMode == FocusConfinementMode.FreeCursor)
            return BuildStatus(FocusModeState.Ready, "free_cursor");

        if (_frameHoldActive)
            return BuildStatus(FocusModeState.Unavailable, "FrameHoldActive");
        if (_displayTransitionActive)
            return BuildStatus(FocusModeState.Unavailable, "DisplayModeTransition");
        if (_modeTransitionActive)
            return BuildStatus(FocusModeState.Unavailable, "ModeTransitionActive");

        var target = _target;
        if (target is null || target.Hwnd == 0)
            return BuildStatus(FocusModeState.Unavailable, "TargetNotFound");

        if (!IsGameSupported(target))
            return BuildStatus(FocusModeState.Unavailable, "UnsupportedGame");

        WindowSnapshot snapshot = _inspectionService.CaptureSnapshot(target.Hwnd, target.GameKind);
        if (!snapshot.Identity.IsWindowValid)
            return BuildStatus(FocusModeState.Unavailable, "InvalidWindow", snapshot);
        if (!snapshot.State.IsVisible)
            return BuildStatus(FocusModeState.Unavailable, "WindowNotVisible", snapshot);
        if (snapshot.State.IsMinimized)
            return BuildStatus(FocusModeState.Unavailable, "WindowMinimized", snapshot);
        if (snapshot.State.IsFullscreenLikeUnknown || snapshot.State.WindowMode == WindowModeKind.FullscreenLikeUnknown)
            return BuildStatus(FocusModeState.Unavailable, "FullscreenModeUnknown", snapshot);

        if (CursorConfinementService.ComputeTargetClipRect(snapshot, _confinementMode) is null)
            return BuildStatus(FocusModeState.Unavailable, "InvalidClientBounds", snapshot);

        return BuildStatus(FocusModeState.Ready, "ready", snapshot);
    }

    bool ValidateSnapshotForActivation(
        WindowSnapshot snapshot,
        FocusTargetRequest target,
        FocusConfinementMode mode,
        out string? failReason,
        out ScreenRect? targetRect)
    {
        targetRect = null;

        if (!snapshot.Identity.IsWindowValid)
        {
            failReason = "InvalidWindow";
            return false;
        }

        if (!_inspectionService.VerifyTargetIdentity(
                snapshot.Identity.Hwnd,
                snapshot.Identity.ProcessId,
                snapshot.Identity.ProcessStartTimeUtc,
                snapshot.Identity.WindowClass))
        {
            failReason = "IdentityChanged";
            return false;
        }

        if (!snapshot.State.IsVisible)
        {
            failReason = "WindowNotVisible";
            return false;
        }

        if (snapshot.State.IsMinimized)
        {
            failReason = "WindowMinimized";
            return false;
        }

        if (snapshot.State.IsFullscreenLikeUnknown || snapshot.State.WindowMode == WindowModeKind.FullscreenLikeUnknown)
        {
            failReason = "FullscreenModeUnknown";
            return false;
        }

        targetRect = CursorConfinementService.ComputeTargetClipRect(snapshot, mode);
        if (targetRect is null)
        {
            failReason = "InvalidClientBounds";
            return false;
        }

        failReason = null;
        return true;
    }

    static bool IsGameSupported(FocusTargetRequest target) => target.GameKind switch
    {
        DetectedGameKind.PlayTogether => true,
        DetectedGameKind.Valorant => false,
        DetectedGameKind.CustomGame => target.AllowCustomGame,
        _ => target.AllowCustomGame
    };

    void EnsureMonitoringStartedLocked(uint targetPid, long epoch)
    {
        if (!_systemEventsSubscribed)
        {
            try
            {
                SystemEvents.SessionSwitch += OnSessionSwitch;
                SystemEvents.DisplaySettingsChanged += OnDisplaySettingsChanged;
                SystemEvents.PowerModeChanged += OnPowerModeChanged;
                _systemEventsSubscribed = true;
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"FocusModeSession: Failed to subscribe SystemEvents ({ex.Message}).");
            }
        }

        if (_monitorThread is { IsAlive: true })
            return;

        var stopSignal = new ManualResetEventSlim(false);
        _monitorStopSignal = stopSignal;

        var thread = new Thread(() => MonitorLoop(targetPid, epoch, stopSignal))
        {
            IsBackground = true,
            Name = "FocusMode-Monitor"
        };
        _monitorThread = thread;
        thread.Start();
    }

    bool SignalMonitorStopLocked()
    {
        if (_monitorThread is null)
            return false;

        _monitorStopSignal?.Set();
        if (_monitorThreadId != 0)
            PostThreadMessage(_monitorThreadId, WmQuit, 0, 0);

        return Thread.CurrentThread != _monitorThread;
    }

    void StopMonitorThreadOutsideLock()
    {
        Thread? thread;
        ManualResetEventSlim? signal;
        lock (_sync)
        {
            thread = _monitorThread;
            signal = _monitorStopSignal;
            _monitorThread = null;
            _monitorStopSignal = null;
            _monitorThreadId = 0;
        }

        if (thread is not null && Thread.CurrentThread != thread)
        {
            try { thread.Join(500); } catch { }
        }
        signal?.Dispose();
    }

    void UnsubscribeSystemEventsLocked()
    {
        if (!_systemEventsSubscribed) return;
        _systemEventsSubscribed = false;
        try
        {
            SystemEvents.SessionSwitch -= OnSessionSwitch;
            SystemEvents.DisplaySettingsChanged -= OnDisplaySettingsChanged;
            SystemEvents.PowerModeChanged -= OnPowerModeChanged;
        }
        catch { }
    }

    void MonitorLoop(uint targetPid, long epoch, ManualResetEventSlim stopSignal)
    {
        nint fgHook = 0;
        nint targetHook = 0;
        WinEventDelegate? hookDelegate = null;

        try
        {
            lock (_sync)
            {
                _monitorThreadId = GetCurrentThreadId();
            }

            hookDelegate = (_, eventType, hwnd, idObject, _, _, _) =>
            {
                if (idObject != 0) return; // Only top-level window events.
                HandleWinEvent(eventType, hwnd, epoch);
            };

            fgHook = SetWinEventHook(
                EventSystemForeground,
                EventSystemForeground,
                0,
                hookDelegate,
                0,
                0,
                WinEventOutOfContext);

            if (targetPid != 0)
            {
                targetHook = SetWinEventHook(
                    EventSystemMinimizeStart,
                    EventObjectLocationChange,
                    0,
                    hookDelegate,
                    targetPid,
                    0,
                    WinEventOutOfContext);
            }

            nint[] waitHandles = { stopSignal.WaitHandle.SafeWaitHandle.DangerousGetHandle() };

            while (!stopSignal.IsSet)
            {
                while (PeekMessage(out var msg, 0, 0, 0, PmRemove))
                {
                    if (msg.message == WmQuit)
                        return;
                    TranslateMessage(ref msg);
                    DispatchMessage(ref msg);
                }

                if (stopSignal.IsSet)
                    return;

                uint waitResult = MsgWaitForMultipleObjects(1, waitHandles, false, MonitorPollIntervalMs, QsAllInput);
                if (waitResult == WaitObject0)
                    return;

                if (waitResult == WaitTimeout)
                    CheckPeriodicInvariants(epoch);
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"FocusModeSession MonitorLoop error: {ex.Message}");
        }
        finally
        {
            if (fgHook != 0) UnhookWinEvent(fgHook);
            if (targetHook != 0) UnhookWinEvent(targetHook);
            GC.KeepAlive(hookDelegate);
        }
    }

    void HandleWinEvent(uint eventType, nint hwnd, long epoch)
    {
        nint expectedHwnd;
        FocusModeState state;
        lock (_sync)
        {
            if (_disposed || _sessionEpoch != epoch)
                return;
            expectedHwnd = _activeHwnd;
            state = _status.State;
        }

        if (eventType == EventSystemForeground)
        {
            if (state == FocusModeState.Arming && hwnd == expectedHwnd)
            {
                CheckPeriodicInvariants(epoch);
            }
            else if (state == FocusModeState.Locked && hwnd != expectedHwnd)
            {
                Release("WindowNotForeground");
            }
            return;
        }

        if (hwnd != expectedHwnd)
            return;

        if (eventType == EventSystemMinimizeStart)
        {
            Release("WindowMinimized");
        }
        else if (eventType == EventObjectDestroy)
        {
            Release("InvalidWindow");
        }
        else if (eventType == EventObjectLocationChange && state == FocusModeState.Locked)
        {
            CheckPeriodicInvariants(epoch);
        }
    }

    void CheckPeriodicInvariants(long epoch)
    {
        FocusModeState state;
        nint hwnd;
        uint pid;
        string? startTime;
        string? className;
        string? monitorKey;
        uint? dpi;
        ScreenRect? activeClip;
        ScreenRect? activeOuterBounds;
        FocusTargetRequest? target;
        FocusConfinementMode mode;
        DateTimeOffset armingDeadline;

        lock (_sync)
        {
            if (_disposed || _sessionEpoch != epoch)
                return;

            state = _status.State;
            hwnd = _activeHwnd;
            pid = _activePid;
            startTime = _activeStartTimeUtc;
            className = _activeClassName;
            monitorKey = _activeMonitorKey;
            dpi = _activeDpi;
            activeClip = _activeClipRect;
            activeOuterBounds = _activeWindowBounds;
            target = _target;
            mode = _confinementMode;
            armingDeadline = _armingDeadlineUtc;
        }

        if (state == FocusModeState.Arming)
        {
            if (target is null || hwnd == 0)
            {
                Release("TargetNotFound");
                return;
            }

            var snap = _inspectionService.CaptureSnapshot(hwnd, target.GameKind);
            if (!ValidateSnapshotForActivation(snap, target, mode, out string? failReason, out ScreenRect? rect))
            {
                Release(failReason!);
                return;
            }

            if (snap.State.IsForeground)
            {
                CompleteActivation(snap, rect!.Value, epoch);
                return;
            }

            int remaining = (int)Math.Ceiling((armingDeadline - DateTimeOffset.UtcNow).TotalSeconds);
            if (remaining <= 0)
            {
                Release("ArmingTimeout");
                return;
            }

            FocusModeStatus? tickStatus = null;
            lock (_sync)
            {
                if (_sessionEpoch == epoch && _status.State == FocusModeState.Arming
                    && _status.ArmingSecondsRemaining != remaining)
                {
                    tickStatus = BuildStatus(
                        FocusModeState.Arming,
                        "arming",
                        snap,
                        armingSecondsRemaining: remaining);
                    _status = tickStatus;
                }
            }
            if (tickStatus is not null)
                PublishStatus(tickStatus);
            return;
        }

        if (state != FocusModeState.Locked)
            return;

        if (!_inspectionService.VerifyTargetIdentity(hwnd, pid, startTime, className))
        {
            Release("IdentityChanged");
            return;
        }

        var snapshot = _inspectionService.CaptureSnapshot(hwnd, target?.GameKind);
        if (!snapshot.Identity.IsWindowValid)
        {
            Release("InvalidWindow");
            return;
        }
        if (snapshot.State.IsMinimized)
        {
            Release("WindowMinimized");
            return;
        }
        if (!snapshot.State.IsVisible)
        {
            Release("WindowNotVisible");
            return;
        }
        if (!snapshot.State.IsForeground)
        {
            Release("WindowNotForeground");
            return;
        }

        string? currentMonitorKey = snapshot.Monitor.StableKey ?? snapshot.Monitor.DeviceName;
        if (!string.Equals(monitorKey, currentMonitorKey, StringComparison.Ordinal)
            || dpi != snapshot.Monitor.Dpi)
        {
            Release("WindowGeometryChanged");
            return;
        }

        ScreenRect? recomputed = CursorConfinementService.ComputeTargetClipRect(snapshot, mode);
        if (recomputed is null
            || activeClip is not { IsValid: true } clip
            || !CursorConfinementService.RectsMatch(recomputed.Value, clip, tolerance: 0)
            || (activeOuterBounds is { IsValid: true } prevOuter
                && !CursorConfinementService.RectsMatch(snapshot.Geometry.OuterBounds, prevOuter, tolerance: 0)))
        {
            Release("WindowGeometryChanged");
            return;
        }

        ScreenRect? currentClip = _backend.GetCurrentClip();
        ScreenRect virtualDesktop = _inspectionService.GetVirtualDesktopBounds();
        if (CursorConfinementService.IsExternalClipPresent(currentClip, virtualDesktop, activeClip))
        {
            Release("ExternalClipConflict");
        }
    }

    void OnWatchdogUnexpectedExit(string sessionToken)
    {
        lock (_sync)
        {
            if (_disposed || !string.Equals(_activeSessionToken, sessionToken, StringComparison.Ordinal))
                return;
        }

        AppLogger.Warn($"FocusModeSession: Watchdog exited unexpectedly for session {sessionToken}; releasing cursor.");
        Release("WatchdogExited");
    }

    void OnSessionSwitch(object sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock
            or SessionSwitchReason.ConsoleDisconnect
            or SessionSwitchReason.RemoteDisconnect)
        {
            Release("SessionLocked");
        }
    }

    void OnDisplaySettingsChanged(object? sender, EventArgs e) =>
        Release("DisplayChanged");

    void OnPowerModeChanged(object sender, PowerModeChangedEventArgs e)
    {
        if (e.Mode == PowerModes.Suspend)
            Release("PowerSuspended");
    }

    FocusModeStatus SetStatusLocked(
        FocusModeState state,
        string reasonCode,
        WindowSnapshot? snapshot = null,
        bool externalConflict = false)
    {
        var status = BuildStatus(state, reasonCode, snapshot, externalConflict: externalConflict);
        _status = status;
        return status;
    }

    FocusModeStatus BuildStatus(
        FocusModeState state,
        string reasonCode,
        WindowSnapshot? snapshot = null,
        ScreenRect? activeClipRect = null,
        int armingSecondsRemaining = 0,
        string? sessionToken = null,
        bool externalConflict = false)
    {
        string? processName = snapshot?.Identity.ProcessName;
        string? displayName = snapshot?.Monitor.DisplayName ?? snapshot?.Monitor.DeviceName;
        nint hwnd = snapshot?.Identity.Hwnd ?? _target?.Hwnd ?? 0;

        return new FocusModeStatus(
            State: state,
            Enabled: _enabled,
            ConfinementMode: _confinementMode,
            ReasonCode: reasonCode,
            LocalizedMessage: FocusModeLocalization.FormatReasonMessage(reasonCode, armingSecondsRemaining, processName),
            TargetHwnd: hwnd,
            TargetProcessName: processName,
            TargetDisplayName: displayName,
            ActiveClipRect: activeClipRect,
            ArmingSecondsRemaining: armingSecondsRemaining,
            SessionToken: sessionToken,
            ExternalConflictDetected: externalConflict);
    }

    void PublishStatus(FocusModeStatus status)
    {
        try
        {
            StatusChanged?.Invoke(this, status);
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"FocusModeSession StatusChanged handler threw: {ex.Message}");
        }
    }
}
