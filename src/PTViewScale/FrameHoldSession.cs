using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text;
using Microsoft.Win32;

enum FrameHoldState
{
    Disabled,
    Unavailable,
    Ready,
    Activating,
    Holding,
    Releasing,
    Error
}

sealed record FrameHoldStatus(
    FrameHoldState State,
    bool Enabled,
    HotkeyBinding Hotkey,
    string? ReasonCode = null,
    string? Message = null,
    nint TargetHwnd = 0,
    uint TargetPid = 0);

sealed class FrameHoldSession : IDisposable
{
    internal const string ChildArgument = "--frame-hold-watchdog";
    internal const string VerifyArgument = "--frame-hold-verify";

    const int WhKeyboardLl = 13;
    const uint WmKeyDown = 0x0100;
    const uint WmKeyUp = 0x0101;
    const uint WmSysKeyDown = 0x0104;
    const uint WmSysKeyUp = 0x0105;
    const uint WmQuit = 0x0012;
    const uint WmNcHitTest = 0x0084;
    const nint HtCaption = 2;
    const uint LlkhfExtended = 0x01;
    const uint LlkhfInjected = 0x10;
    const uint StateSystemInvisible = 0x00008000;
    const uint StateSystemOffscreen = 0x00010000;
    const uint InputMouse = 0;
    const uint MouseEventfRightDown = 0x0008;
    const uint MouseEventfRightUp = 0x0010;
    const int VkRButton = 0x02;
    const int VkShift = 0x10;
    const int VkControl = 0x11;
    const int VkMenu = 0x12;
    const int VkLWin = 0x5B;
    const int VkRWin = 0x5C;
    const uint GuiInMenuMode = 0x00000004;

    enum HookInstallState { Stopped, Starting, Installed, Failed }

    readonly object _sync = new();
    readonly object _lifecycleSync = new();
    readonly object _watchdogSync = new();
    readonly Func<(nint Hwnd, uint Pid)> _targetFinder;
    readonly bool _enableHook;
    readonly bool _enableWatchdog;
    readonly Action<bool>? _sendRightButtonOverride;
    readonly AutoResetEvent _workerWake = new(false);

    bool _disposed;
    bool _enabled;
    long _lifecycleEpoch;
    bool _viewportConflict;
    bool _sessionLocked;
    bool _hotkeyDown;
    bool _toggleRequested;
    bool _rightButtonHeld;
    bool _hasSavedCursor;
    Native.Point _savedCursor;
    nint _activeHwnd;
    uint _activePid;
    string? _activeStartTimeUtc;
    nint _cachedTargetHwnd;
    uint _cachedTargetPid;
    HotkeyBinding _hotkey = HotkeyBinding.DefaultFrameHold;
    FrameHoldStatus _status;

    Thread? _hookThread;
    uint _hookThreadId;
    nint _hookHandle;
    LowLevelKeyboardProc? _hookProcKeepAlive;
    ManualResetEventSlim? _hookReady;
    HookInstallState _hookState = HookInstallState.Stopped;

    Thread? _workerThread;
    Process? _watchdogProcess;
    bool _watchdogArmed;
    bool _sessionEventsSubscribed;
    bool _domainEventsSubscribed;

    internal event EventHandler<FrameHoldStatus>? StatusChanged;

    internal FrameHoldSession(
        Func<(nint Hwnd, uint Pid)>? targetFinder = null,
        bool enableHook = true,
        bool enableWatchdog = true,
        Action<bool>? sendRightButtonOverride = null)
    {
        _targetFinder = targetFinder ?? ViewportSession.FindTarget;
        _enableHook = enableHook;
        _enableWatchdog = enableWatchdog;
        _sendRightButtonOverride = sendRightButtonOverride;
        _status = new FrameHoldStatus(
            FrameHoldState.Disabled,
            false,
            _hotkey,
            "disabled",
            Localization.T("Đang tắt.", "Disabled."));
    }

    internal FrameHoldStatus CurrentStatus
    {
        get { lock (_sync) return _status; }
    }

    internal FrameHoldState State
    {
        get { lock (_sync) return _status.State; }
    }

    internal bool IsHolding
    {
        get
        {
            lock (_sync)
                return _status.State is FrameHoldState.Activating or FrameHoldState.Holding or FrameHoldState.Releasing;
        }
    }

    internal void SetEnabled(bool enabled)
    {
        bool changed;
        long epoch;
        lock (_sync)
        {
            if (_disposed) return;
            changed = _enabled != enabled;
            _enabled = enabled;
            _hotkeyDown = false;
            _toggleRequested = false;
            epoch = ++_lifecycleEpoch;
            _hookState = enabled
                ? (_enableHook ? HookInstallState.Starting : HookInstallState.Installed)
                : HookInstallState.Stopped;
        }

        if (!enabled)
        {
            ReleaseCore("disabled");
            SignalRuntimeStop();
            UpdateStatus(new FrameHoldStatus(
                FrameHoldState.Disabled,
                false,
                GetHotkeySnapshot(),
                "disabled",
                Localization.T("Đang tắt.", "Disabled.")));
            ThreadPool.QueueUserWorkItem(_ => StopRuntimeResourcesForEpoch(epoch));
            if (changed) AppLogger.Info("FrameHold disabled");
            return;
        }

        SubscribeSystemEvents();
        ThreadPool.QueueUserWorkItem(_ => StartRuntimeResourcesForEpoch(epoch));
        if (changed) AppLogger.Info($"FrameHold enabled (hotkey={GetHotkeySnapshot().CanonicalText})");
        RefreshStatus();
    }

    internal void SetHotkey(HotkeyBinding hotkey)
    {
        bool wasHolding;
        bool enabled;
        lock (_sync)
        {
            if (_disposed) return;
            if (_hotkey == hotkey) return;
            _hotkey = hotkey;
            _hotkeyDown = false;
            _toggleRequested = false;
            wasHolding = _rightButtonHeld || _status.State is FrameHoldState.Activating or FrameHoldState.Holding;
            enabled = _enabled;
        }

        AppLogger.Info($"FrameHold hotkey updated to {hotkey.CanonicalText}");
        if (wasHolding)
            ReleaseCore("hotkey_changed");

        if (!enabled)
        {
            UpdateStatus(new FrameHoldStatus(
                FrameHoldState.Disabled,
                false,
                hotkey,
                "disabled",
                Localization.T("Đang tắt.", "Disabled.")));
            return;
        }

        RefreshStatus();
    }

    internal void SetViewportConflict(bool hasConflict)
    {
        bool wasHolding;
        bool enabled;
        lock (_sync)
        {
            if (_disposed) return;
            if (_viewportConflict == hasConflict) return;
            _viewportConflict = hasConflict;
            wasHolding = _rightButtonHeld || _status.State is FrameHoldState.Activating or FrameHoldState.Holding;
            enabled = _enabled;
        }

        if (hasConflict && wasHolding)
            ReleaseCore("viewport_conflict");

        if (enabled)
            RefreshStatus();
    }

    internal void RefreshStatus()
    {
        lock (_sync)
        {
            if (_disposed) return;
            if (!_enabled)
            {
                UpdateStatusLocked(new FrameHoldStatus(
                    FrameHoldState.Disabled,
                    false,
                    _hotkey,
                    "disabled",
                    Localization.T("Đang tắt.", "Disabled.")));
                return;
            }
            if (_status.State is FrameHoldState.Activating or FrameHoldState.Holding or FrameHoldState.Releasing)
                return;
        }

        var evaluated = EvaluateEligibility(requireForeground: false, out _, out _, out _);
        UpdateStatus(evaluated);
    }

    internal void EmergencyRestore()
    {
        ReleaseCore("emergency_restore");
        if (IsEnabledSnapshot())
            RefreshStatus();
    }

    public void Dispose()
    {
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            _enabled = false;
            ++_lifecycleEpoch;
            _hookState = HookInstallState.Stopped;
        }

        ReleaseCore("app_exit");
        SignalRuntimeStop();
        UnsubscribeSystemEvents();
        StopWatchdog(waitMs: 250);
    }

    bool IsEnabledSnapshot()
    {
        lock (_sync) return _enabled && !_disposed;
    }

    HotkeyBinding GetHotkeySnapshot()
    {
        lock (_sync) return _hotkey;
    }

    void SignalRuntimeStop()
    {
        uint tid;
        lock (_sync)
        {
            tid = _hookThreadId;
        }
        try { _workerWake.Set(); }
        catch (ObjectDisposedException) { }
        if (tid != 0)
            PostThreadMessageW(tid, WmQuit, 0, 0);
    }

    void StartRuntimeResourcesForEpoch(long epoch)
    {
        lock (_lifecycleSync)
        {
            lock (_sync)
            {
                if (_disposed || !_enabled || _lifecycleEpoch != epoch) return;
            }
            if (_enableWatchdog)
                EnsureWatchdogStarted();
            if (_enableHook)
                EnsureHookThreadStarted();
            EnsureWorkerThreadStarted();
        }
        if (IsEnabledSnapshot())
            RefreshStatus();
    }

    void StopRuntimeResourcesForEpoch(long epoch)
    {
        lock (_lifecycleSync)
        {
            lock (_sync)
            {
                if (_disposed || _enabled || _lifecycleEpoch != epoch) return;
            }
            StopWorkerThread();
            StopHookThread();
            StopWatchdog(waitMs: 500);
            UnsubscribeSystemEvents();
        }
    }

    void SubscribeSystemEvents()
    {
        lock (_sync)
        {
            if (!_sessionEventsSubscribed)
            {
                SystemEvents.SessionSwitch += OnSessionSwitch;
                _sessionEventsSubscribed = true;
            }
            if (!_domainEventsSubscribed)
            {
                AppDomain.CurrentDomain.ProcessExit += OnProcessExit;
                AppDomain.CurrentDomain.UnhandledException += OnUnhandledException;
                _domainEventsSubscribed = true;
            }
        }
    }

    void UnsubscribeSystemEvents()
    {
        bool unsubSession, unsubDomain;
        lock (_sync)
        {
            unsubSession = _sessionEventsSubscribed;
            _sessionEventsSubscribed = false;
            unsubDomain = _domainEventsSubscribed;
            _domainEventsSubscribed = false;
        }
        if (unsubSession)
        {
            try { SystemEvents.SessionSwitch -= OnSessionSwitch; }
            catch { }
        }
        if (unsubDomain)
        {
            try
            {
                AppDomain.CurrentDomain.ProcessExit -= OnProcessExit;
                AppDomain.CurrentDomain.UnhandledException -= OnUnhandledException;
            }
            catch { }
        }
    }

    void OnSessionSwitch(object? sender, SessionSwitchEventArgs e)
    {
        if (e.Reason is SessionSwitchReason.SessionLock
            or SessionSwitchReason.ConsoleDisconnect
            or SessionSwitchReason.RemoteDisconnect)
        {
            lock (_sync) _sessionLocked = true;
            ReleaseCore("session_switch");
            if (IsEnabledSnapshot()) RefreshStatus();
        }
        else if (e.Reason is SessionSwitchReason.SessionUnlock
            or SessionSwitchReason.ConsoleConnect
            or SessionSwitchReason.RemoteConnect)
        {
            lock (_sync) _sessionLocked = false;
            if (IsEnabledSnapshot()) RefreshStatus();
        }
    }

    void OnProcessExit(object? sender, EventArgs e) => ReleaseCore("app_exit");
    void OnUnhandledException(object? sender, UnhandledExceptionEventArgs e) => ReleaseCore("unhandled_exception");

    void EnsureWorkerThreadStarted()
    {
        lock (_sync)
        {
            if (_workerThread is { IsAlive: true }) return;
            _workerThread = new Thread(WorkerLoop)
            {
                IsBackground = true,
                Name = "FrameHold-Monitor"
            };
            _workerThread.Start();
        }
    }

    void StopWorkerThread()
    {
        Thread? thread;
        lock (_sync)
        {
            thread = _workerThread;
            _workerThread = null;
        }
        if (thread == null) return;
        _workerWake.Set();
        if (Thread.CurrentThread != thread)
            thread.Join(1500);
    }

    void WorkerLoop()
    {
        while (IsEnabledSnapshot())
        {
            bool toggle;
            bool holding;
            lock (_sync)
            {
                toggle = _toggleRequested;
                _toggleRequested = false;
                holding = _rightButtonHeld || _status.State == FrameHoldState.Holding;
            }

            if (toggle)
            {
                if (holding)
                    ReleaseCore("hotkey_toggle");
                else
                    TryActivate();
            }
            else if (holding)
            {
                if (CheckActiveHoldInvalidReason() is { } reason)
                    ReleaseCore(reason);
            }
            else
            {
                RefreshStatus();
            }

            int waitMs;
            lock (_sync)
            {
                if (!_enabled || _disposed) break;
                waitMs = _rightButtonHeld || _status.State == FrameHoldState.Holding ? 100 : 400;
            }
            _workerWake.WaitOne(waitMs);
        }
    }

    void EnsureHookThreadStarted()
    {
        ManualResetEventSlim? ready;
        lock (_sync)
        {
            if (_hookThread is { IsAlive: true }) return;
            _hookState = HookInstallState.Starting;
            _hookReady = new ManualResetEventSlim(false);
            ready = _hookReady;
            _hookThread = new Thread(HookThreadMain)
            {
                IsBackground = true,
                Name = "FrameHold-Hotkey"
            };
            _hookThread.Start();
        }
        ready.Wait(1500);
    }

    void StopHookThread()
    {
        Thread? thread;
        uint tid;
        lock (_sync)
        {
            thread = _hookThread;
            tid = _hookThreadId;
            _hookThread = null;
            _hookThreadId = 0;
            _hookState = HookInstallState.Stopped;
        }
        if (tid != 0)
            PostThreadMessageW(tid, WmQuit, 0, 0);
        if (thread != null && Thread.CurrentThread != thread)
            thread.Join(1500);
        lock (_sync)
        {
            _hookReady?.Dispose();
            _hookReady = null;
        }
    }

    void HookThreadMain()
    {
        uint tid = GetCurrentThreadId();
        _hookProcKeepAlive = HookCallback;
        nint mod = Native.GetModuleHandleW(null);
        nint hook = SetWindowsHookExW(WhKeyboardLl, _hookProcKeepAlive, mod, 0);
        lock (_sync)
        {
            _hookThreadId = tid;
            _hookHandle = hook;
            _hookState = hook != 0 ? HookInstallState.Installed : HookInstallState.Failed;
            _hookReady?.Set();
        }

        if (hook == 0)
        {
            AppLogger.Warn($"FrameHold failed to install WH_KEYBOARD_LL hook (err={Marshal.GetLastPInvokeError()})");
            return;
        }

        try
        {
            while (Native.GetMessageW(out var msg, 0, 0, 0) > 0)
            {
                Native.TranslateMessage(ref msg);
                Native.DispatchMessageW(ref msg);
            }
        }
        finally
        {
            UnhookWindowsHookEx(hook);
            lock (_sync)
            {
                if (_hookHandle == hook) _hookHandle = 0;
                if (_hookState == HookInstallState.Installed)
                    _hookState = HookInstallState.Stopped;
            }
        }
    }

    nint HookCallback(int nCode, nint wParam, nint lParam)
    {
        if (nCode < 0)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        uint msg = (uint)wParam;
        bool isDown = msg is WmKeyDown or WmSysKeyDown;
        bool isUp = msg is WmKeyUp or WmSysKeyUp;
        if (!isDown && !isUp)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        var kb = Marshal.PtrToStructure<KbdLlHookStruct>(lParam);
        if ((kb.flags & LlkhfInjected) != 0 && !AppLogger.IsFixtureMode)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        HotkeyBinding hotkey;
        bool enabled;
        bool holding;
        bool conflict;
        nint cachedHwnd;
        lock (_sync)
        {
            enabled = _enabled && !_disposed;
            hotkey = _hotkey;
            holding = _rightButtonHeld || _status.State is FrameHoldState.Holding or FrameHoldState.Activating;
            conflict = _viewportConflict || _sessionLocked;
            cachedHwnd = _activeHwnd != 0 ? _activeHwnd : _cachedTargetHwnd;
        }

        if (!enabled)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        bool keyMatches = kb.vkCode == hotkey.VirtualKey
            || (hotkey.VirtualKey == HotkeyBinding.VkOem3 && kb.scanCode == 0x29 && (kb.flags & LlkhfExtended) == 0);
        if (!keyMatches)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        if (isUp)
        {
            lock (_sync) _hotkeyDown = false;
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);
        }

        if (GetCurrentModifiers(out bool winDown) != hotkey.Modifiers || winDown)
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        nint fg = GetForegroundWindow();
        bool fgIsTarget = fg != 0 && (fg == cachedHwnd || IsForegroundTargetFast(fg));
        if (!holding && (!fgIsTarget || conflict))
            return CallNextHookEx(_hookHandle, nCode, wParam, lParam);

        bool shouldTrigger = false;
        lock (_sync)
        {
            if (!_hotkeyDown)
            {
                _hotkeyDown = true;
                _toggleRequested = true;
                shouldTrigger = true;
            }
        }
        if (shouldTrigger)
            _workerWake.Set();

        return (nint)1;
    }

    bool IsForegroundTargetFast(nint fg)
    {
        try
        {
            var (hwnd, pid) = _targetFinder();
            if (hwnd != 0)
            {
                lock (_sync)
                {
                    _cachedTargetHwnd = hwnd;
                    _cachedTargetPid = pid;
                }
            }
            return hwnd != 0 && fg == hwnd;
        }
        catch
        {
            return false;
        }
    }

    static uint GetCurrentModifiers(out bool winDown)
    {
        uint mods = 0;
        if ((GetAsyncKeyState(VkControl) & 0x8000) != 0) mods |= HotkeyBinding.ModControl;
        if ((GetAsyncKeyState(VkMenu) & 0x8000) != 0) mods |= HotkeyBinding.ModAlt;
        if ((GetAsyncKeyState(VkShift) & 0x8000) != 0) mods |= HotkeyBinding.ModShift;
        winDown = (GetAsyncKeyState(VkLWin) & 0x8000) != 0 || (GetAsyncKeyState(VkRWin) & 0x8000) != 0;
        return mods;
    }

    internal FrameHoldStatus EvaluateEligibility(
        bool requireForeground,
        out nint targetHwnd,
        out uint targetPid,
        out Native.Point titleBarPoint)
    {
        targetHwnd = 0;
        targetPid = 0;
        titleBarPoint = default;

        HotkeyBinding hotkey;
        bool enabled;
        bool conflict;
        bool sessionLocked;
        bool hookFailed;
        lock (_sync)
        {
            enabled = _enabled && !_disposed;
            hotkey = _hotkey;
            conflict = _viewportConflict;
            sessionLocked = _sessionLocked;
            hookFailed = _enableHook && _hookState == HookInstallState.Failed;
        }

        if (!enabled)
            return new FrameHoldStatus(FrameHoldState.Disabled, false, hotkey, "disabled", Localization.T("Đang tắt.", "Disabled."));

        if (hookFailed)
            return new FrameHoldStatus(FrameHoldState.Error, true, hotkey, "hotkey_unavailable",
                Localization.T("Không thể khởi tạo phím tắt giữ khung hình.", "Unable to initialize Frame Hold hotkey listener."));

        if (sessionLocked)
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "session_locked",
                Localization.T("Phiên Windows đang bị khóa.", "Windows session is locked."));

        if (conflict)
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "viewport_conflict",
                Localization.T("Đang bật chế độ khung rộng hoặc đổi màn hình.", "Viewport scaling or display mode is active."));

        nint hwnd;
        uint pid;
        try
        {
            (hwnd, pid) = _targetFinder();
        }
        catch (InvalidOperationException ex)
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "multiple_targets", ex.Message);
        }
        catch (Exception ex)
        {
            return new FrameHoldStatus(FrameHoldState.Error, true, hotkey, "error", ex.Message);
        }

        if (hwnd == 0 || pid == 0 || !Native.IsWindow(hwnd))
        {
            lock (_sync)
            {
                _cachedTargetHwnd = 0;
                _cachedTargetPid = 0;
            }
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_found", ViewportSession.MissingTarget);
        }

        lock (_sync)
        {
            _cachedTargetHwnd = hwnd;
            _cachedTargetPid = pid;
        }

        if (Native.GetWindowThreadProcessId(hwnd, out uint actualPid) == 0 || actualPid != pid
            || Native.TryGetProcessStartTimeUtc(pid) == null)
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_found", ViewportSession.MissingTarget);
        }

        if (!Native.IsWindowVisible(hwnd) || Native.IsIconic(hwnd))
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_minimized",
                Localization.T("Cửa sổ game đang thu nhỏ.", "Game window is minimized."), hwnd, pid);
        }

        if (!HasWindowedTitleBarStyle(hwnd))
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_windowed",
                Localization.T("Hãy chuyển game sang chế độ cửa sổ có thanh tiêu đề.", "Switch the game to windowed mode with a title bar."), hwnd, pid);
        }

        if (Native.SendMessageTimeoutW(hwnd, Native.WmNull, 0, 0, Native.SmtoAbortIfHung, 100, out _) == 0)
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_hung",
                Localization.T("Cửa sổ game không phản hồi.", "Game window is not responding."), hwnd, pid);
        }

        if (requireForeground && GetForegroundWindow() != hwnd)
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_foreground",
                Localization.T("Hãy đưa cửa sổ game lên trên cùng.", "Focus the game window first."), hwnd, pid);
        }

        if (requireForeground && IsRButtonPhysicallyDown())
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "rbutton_held",
                Localization.T("Hãy thả chuột phải trước khi giữ khung hình.", "Release the right mouse button first."), hwnd, pid);
        }

        if (!TryFindTitleBarPoint(hwnd, out titleBarPoint))
        {
            return new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "titlebar_unavailable",
                Localization.T("Không tìm thấy vùng thanh tiêu đề hợp lệ.", "No valid title bar area found."), hwnd, pid);
        }

        targetHwnd = hwnd;
        targetPid = pid;
        return new FrameHoldStatus(FrameHoldState.Ready, true, hotkey, "ready",
            Localization.T("Sẵn sàng giữ khung hình.", "Ready to hold frame."), hwnd, pid);
    }

    internal bool TryActivate()
    {
        HotkeyBinding hotkey;
        lock (_sync)
        {
            if (_disposed || !_enabled || _rightButtonHeld
                || _status.State is FrameHoldState.Activating or FrameHoldState.Holding or FrameHoldState.Releasing)
                return false;
            hotkey = _hotkey;
            _status = new FrameHoldStatus(FrameHoldState.Activating, true, hotkey, "activating",
                Localization.T("Đang kích hoạt giữ khung hình...", "Activating frame hold..."));
        }
        EmitStatus(_status);

        var check = EvaluateEligibility(requireForeground: true, out nint hwnd, out uint pid, out var targetPt);
        if (check.State != FrameHoldState.Ready || hwnd == 0)
        {
            AppLogger.Warn($"FrameHold activation skipped: {check.ReasonCode}");
            UpdateStatus(check);
            return false;
        }

        string? startTime = Native.TryGetProcessStartTimeUtc(pid);
        if (startTime == null)
        {
            var fail = new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_found", ViewportSession.MissingTarget);
            UpdateStatus(fail);
            return false;
        }

        bool cursorMoved = false;
        Native.Point savedCursor = default;
        bool hasSavedCursor = GetCursorPos(out savedCursor);

        try
        {
            if (!SetCursorPos(targetPt.X, targetPt.Y))
            {
                AppLogger.Warn($"FrameHold SetCursorPos failed (err={Marshal.GetLastPInvokeError()})");
                var fail = new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "titlebar_unavailable",
                    Localization.T("Không thể di chuyển con trỏ tới thanh tiêu đề.", "Unable to move cursor to title bar."), hwnd, pid);
                UpdateStatus(fail);
                return false;
            }
            cursorMoved = true;

            if (!GetCursorPos(out var actualPt)
                || Math.Abs(actualPt.X - targetPt.X) > 2
                || Math.Abs(actualPt.Y - targetPt.Y) > 2
                || GetForegroundWindow() != hwnd
                || WindowFromPoint(actualPt) != hwnd)
            {
                AppLogger.Warn("FrameHold pre-input verification failed (cursor or foreground mismatch)");
                if (hasSavedCursor && GetForegroundWindow() == hwnd)
                    SetCursorPos(savedCursor.X, savedCursor.Y);
                var fail = new FrameHoldStatus(FrameHoldState.Unavailable, true, hotkey, "target_not_foreground",
                    Localization.T("Cửa sổ hoặc con trỏ đã thay đổi trước khi giữ.", "Window or cursor changed before hold."), hwnd, pid);
                UpdateStatus(fail);
                return false;
            }

            if (_enableWatchdog && !ArmWatchdog(hwnd, pid))
            {
                AppLogger.Warn("FrameHold watchdog arm failed; aborting hold for safety");
                if (hasSavedCursor && GetForegroundWindow() == hwnd)
                    SetCursorPos(savedCursor.X, savedCursor.Y);
                var fail = new FrameHoldStatus(FrameHoldState.Error, true, hotkey, "watchdog_unavailable",
                    Localization.T("Không khởi động được tiến trình bảo vệ giữ khung hình.", "Unable to arm Frame Hold safety watchdog."), hwnd, pid);
                UpdateStatus(fail);
                return false;
            }

            lock (_sync)
            {
                if (_disposed || !_enabled || _viewportConflict || _sessionLocked)
                {
                    if (_enableWatchdog) DisarmWatchdog();
                    if (hasSavedCursor && GetForegroundWindow() == hwnd)
                        SetCursorPos(savedCursor.X, savedCursor.Y);
                    return false;
                }
                _activeHwnd = hwnd;
                _activePid = pid;
                _activeStartTimeUtc = startTime;
                _savedCursor = savedCursor;
                _hasSavedCursor = hasSavedCursor;
                _rightButtonHeld = true;
            }

            SendRightMouseButton(down: true);

            var holdingStatus = new FrameHoldStatus(
                FrameHoldState.Holding,
                true,
                hotkey,
                "holding",
                Localization.T("Đang giữ khung hình.", "Holding frame."),
                hwnd,
                pid);
            UpdateStatus(holdingStatus);
            try { _workerWake.Set(); }
            catch (ObjectDisposedException) { }
            AppLogger.Info($"FrameHold activated (hwnd=0x{hwnd:X}, pid={pid})");
            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Error("FrameHold activation failed", ex);
            if (_rightButtonHeld)
                ReleaseCore("activation_error");
            else
            {
                if (_enableWatchdog) DisarmWatchdog();
                if (cursorMoved && hasSavedCursor && GetForegroundWindow() == hwnd)
                    SetCursorPos(savedCursor.X, savedCursor.Y);
                UpdateStatus(new FrameHoldStatus(FrameHoldState.Error, IsEnabledSnapshot(), hotkey, "error", ex.Message));
            }
            return false;
        }
    }

    internal void ReleaseCore(string reason)
    {
        nint hwnd;
        bool wasHeld;
        bool hasSavedCursor;
        Native.Point savedCursor;
        HotkeyBinding hotkey;
        bool enabled;

        lock (_sync)
        {
            wasHeld = _rightButtonHeld;
            if (!wasHeld && _status.State is not (FrameHoldState.Activating or FrameHoldState.Holding))
                return;

            _rightButtonHeld = false;
            hwnd = _activeHwnd;
            hasSavedCursor = _hasSavedCursor;
            savedCursor = _savedCursor;
            _activeHwnd = 0;
            _activePid = 0;
            _activeStartTimeUtc = null;
            _hasSavedCursor = false;
            hotkey = _hotkey;
            enabled = _enabled && !_disposed;
            _status = new FrameHoldStatus(FrameHoldState.Releasing, enabled, hotkey, reason,
                Localization.T("Đang tiếp tục khung hình...", "Resuming frame..."));
        }
        EmitStatus(_status);

        try
        {
            if (wasHeld)
            {
                bool gameStillForeground = hwnd != 0 && Native.IsWindow(hwnd) && GetForegroundWindow() == hwnd;
                if (gameStillForeground && hasSavedCursor)
                {
                    // Restore cursor before RIGHTUP when game is still foreground so DefWindowProc
                    // does not pop up the title-bar system menu on WM_NCRBUTTONUP.
                    SetCursorPos(savedCursor.X, savedCursor.Y);
                }
                SendRightMouseButton(down: false);
                DismissMenuIfOpen(hwnd);
                AppLogger.Info($"FrameHold released (reason={reason}, hwnd=0x{hwnd:X})");
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error($"FrameHold release error (reason={reason})", ex);
        }
        finally
        {
            if (_enableWatchdog)
                DisarmWatchdog();
        }

        if (!enabled)
        {
            UpdateStatus(new FrameHoldStatus(FrameHoldState.Disabled, false, hotkey, "disabled",
                Localization.T("Đang tắt.", "Disabled.")));
        }
        else
        {
            var next = EvaluateEligibility(requireForeground: false, out _, out _, out _);
            UpdateStatus(next);
        }
    }

    string? CheckActiveHoldInvalidReason()
    {
        nint hwnd;
        uint pid;
        string? startTime;
        bool enabled;
        bool conflict;
        bool locked;
        lock (_sync)
        {
            hwnd = _activeHwnd;
            pid = _activePid;
            startTime = _activeStartTimeUtc;
            enabled = _enabled && !_disposed;
            conflict = _viewportConflict;
            locked = _sessionLocked;
        }

        if (!enabled) return "disabled";
        if (locked) return "session_switch";
        if (conflict) return "viewport_conflict";
        if (hwnd == 0 || !Native.IsWindow(hwnd)) return "target_closed";
        if (Native.GetWindowThreadProcessId(hwnd, out uint currentPid) == 0 || currentPid != pid) return "target_closed";
        if (startTime != null && Native.TryGetProcessStartTimeUtc(pid) != startTime) return "target_closed";
        if (!Native.IsWindowVisible(hwnd)) return "target_hidden";
        if (Native.IsIconic(hwnd)) return "target_minimized";
        if (!HasWindowedTitleBarStyle(hwnd)) return "style_changed";
        if (GetForegroundWindow() != hwnd) return "focus_lost";
        return null;
    }

    internal static bool HasWindowedTitleBarStyle(nint hwnd)
    {
        long style = Native.GetWindowLongPtr(hwnd, -16).ToInt64();
        if ((style & Native.WsCaption) != Native.WsCaption) return false;

        var tbi = new TitleBarInfo { cbSize = Marshal.SizeOf<TitleBarInfo>() };
        if (GetTitleBarInfo(hwnd, ref tbi))
        {
            if ((tbi.rgstate[0] & StateSystemInvisible) != 0) return false;
            if (tbi.rcTitleBar.Right <= tbi.rcTitleBar.Left || tbi.rcTitleBar.Bottom <= tbi.rcTitleBar.Top) return false;
        }
        return true;
    }

    internal static bool TryFindTitleBarPoint(nint hwnd, out Native.Point point)
    {
        point = default;
        if (!Native.IsWindow(hwnd) || !Native.IsWindowVisible(hwnd) || Native.IsIconic(hwnd))
            return false;
        if (!HasWindowedTitleBarStyle(hwnd))
            return false;
        if (!Native.GetWindowRect(hwnd, out var winRect))
            return false;

        Native.Rect bar;
        var tbi = new TitleBarInfo { cbSize = Marshal.SizeOf<TitleBarInfo>() };
        if (GetTitleBarInfo(hwnd, ref tbi)
            && (tbi.rgstate[0] & StateSystemInvisible) == 0
            && tbi.rcTitleBar.Right > tbi.rcTitleBar.Left
            && tbi.rcTitleBar.Bottom > tbi.rcTitleBar.Top)
        {
            bar = tbi.rcTitleBar;
        }
        else
        {
            uint fallbackDpi = Native.GetDpiForWindow(hwnd);
            if (fallbackDpi == 0) fallbackDpi = 96;
            int estHeight = Math.Max(24, (int)Math.Round(30 * fallbackDpi / 96.0));
            bar = new Native.Rect
            {
                Left = winRect.Left + 8,
                Top = winRect.Top + 4,
                Right = winRect.Right - 8,
                Bottom = Math.Min(winRect.Bottom, winRect.Top + 4 + estHeight)
            };
        }

        nint monitor = Native.MonitorFromWindow(hwnd, 2);
        if (monitor != 0)
        {
            var mi = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
            if (Native.GetMonitorInfo(monitor, ref mi))
            {
                bar = new Native.Rect
                {
                    Left = Math.Max(bar.Left, mi.monitor.Left),
                    Top = Math.Max(bar.Top, mi.monitor.Top),
                    Right = Math.Min(bar.Right, mi.monitor.Right),
                    Bottom = Math.Min(bar.Bottom, mi.monitor.Bottom)
                };
            }
        }

        int width = bar.Right - bar.Left;
        int height = bar.Bottom - bar.Top;
        if (width <= 8 || height <= 4) return false;

        uint dpi = Native.GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;
        int leftMargin = Math.Max(height + 8, (int)Math.Round(36 * dpi / 96.0));
        int rightMargin = Math.Max(height * 4, (int)Math.Round(144 * dpi / 96.0));

        int[] yCandidates =
        [
            bar.Top + height / 2,
            bar.Top + Math.Max(2, (height * 2) / 3),
            bar.Top + Math.Max(2, height / 3)
        ];

        int safeLeft = bar.Left + leftMargin;
        int safeRight = bar.Right - rightMargin;
        if (safeRight > safeLeft + 8)
        {
            double[] fractions = [0.50, 0.35, 0.65, 0.20, 0.80];
            foreach (int y in yCandidates)
            {
                foreach (double f in fractions)
                {
                    int x = safeLeft + (int)Math.Round((safeRight - safeLeft) * f);
                    if (IsVerifiedCaptionPoint(hwnd, x, y, out bool timedOut))
                    {
                        point = new Native.Point { X = x, Y = y };
                        return true;
                    }
                    if (timedOut) return false;
                }
            }
        }

        int step = Math.Max(4, width / 16);
        foreach (int y in yCandidates)
        {
            for (int x = bar.Left + 4; x <= bar.Right - 4; x += step)
            {
                if (IsVerifiedCaptionPoint(hwnd, x, y, out bool timedOut))
                {
                    point = new Native.Point { X = x, Y = y };
                    return true;
                }
                if (timedOut) return false;
            }
        }

        return false;
    }

    static bool IsVerifiedCaptionPoint(nint hwnd, int x, int y, out bool timedOut)
    {
        timedOut = false;
        var pt = new Native.Point { X = x, Y = y };
        if (WindowFromPoint(pt) != hwnd) return false;
        nint lParam = MakeLParam(x, y);
        if (Native.SendMessageTimeoutW(hwnd, WmNcHitTest, 0, lParam, Native.SmtoAbortIfHung, 50, out nint hit) == 0)
        {
            timedOut = Marshal.GetLastPInvokeError() == 1460; // ERROR_TIMEOUT
            return false;
        }
        return hit == HtCaption;
    }

    static nint MakeLParam(int x, int y) => (nint)(((y & 0xFFFF) << 16) | (x & 0xFFFF));

    static bool IsRButtonPhysicallyDown() => (GetAsyncKeyState(VkRButton) & 0x8000) != 0;

    void SendRightMouseButton(bool down)
    {
        if (_sendRightButtonOverride != null)
        {
            _sendRightButtonOverride(down);
            return;
        }
        SendRightMouseInput(down);
    }

    static void SendRightMouseInput(bool down)
    {
        var input = new Input
        {
            type = InputMouse,
            u = new InputUnion
            {
                mi = new MouseInput
                {
                    dwFlags = down ? MouseEventfRightDown : MouseEventfRightUp
                }
            }
        };
        uint sent = SendInput(1, [input], Marshal.SizeOf<Input>());
        if (sent != 1)
            throw Native.Failure(down ? "SendInput(RIGHTDOWN) failed" : "SendInput(RIGHTUP) failed");
    }

    static void DismissMenuIfOpen(nint hwnd)
    {
        if (hwnd == 0 || !Native.IsWindow(hwnd)) return;
        uint tid = Native.GetWindowThreadProcessId(hwnd, out _);
        if (tid == 0) return;
        var gui = new GuiThreadInfo { cbSize = Marshal.SizeOf<GuiThreadInfo>() };
        if (GetGUIThreadInfo(tid, ref gui) && (gui.flags & GuiInMenuMode) != 0)
            Native.PostMessageW(hwnd, 0x001F /* WM_CANCELMODE */, 0, 0);
    }

    void UpdateStatus(FrameHoldStatus next)
    {
        bool changed;
        lock (_sync)
        {
            changed = _status != next;
            _status = next;
        }
        if (changed) EmitStatus(next);
    }

    void UpdateStatusLocked(FrameHoldStatus next)
    {
        bool changed = _status != next;
        _status = next;
        if (changed)
            ThreadPool.QueueUserWorkItem(_ => EmitStatus(next));
    }

    void EmitStatus(FrameHoldStatus status)
    {
        try { StatusChanged?.Invoke(this, status); }
        catch (Exception ex) { AppLogger.Error("FrameHold StatusChanged handler failed", ex); }
    }

    void EnsureWatchdogStarted()
    {
        lock (_watchdogSync)
        {
            if (_watchdogProcess is { HasExited: false }) return;
            _watchdogProcess?.Dispose();
            _watchdogProcess = StartWatchdogProcess(Environment.ProcessId);
            _watchdogArmed = false;
        }
    }

    bool ArmWatchdog(nint hwnd, uint pid)
    {
        try
        {
            lock (_watchdogSync)
            {
                if (_watchdogProcess is not { HasExited: false })
                {
                    _watchdogProcess?.Dispose();
                    _watchdogProcess = StartWatchdogProcess(Environment.ProcessId);
                    _watchdogArmed = false;
                }
                var proc = _watchdogProcess;
                if (proc == null || proc.HasExited) return false;
                proc.StandardInput.WriteLine($"HOLD {hwnd} {pid}");
                proc.StandardInput.Flush();
                string? reply = proc.StandardOutput.ReadLine();
                bool ok = string.Equals(reply, "OK", StringComparison.Ordinal);
                _watchdogArmed = ok;
                return ok;
            }
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"FrameHold ArmWatchdog failed: {ex.Message}");
            return false;
        }
    }

    void DisarmWatchdog()
    {
        // Never block the UI thread on watchdog pipe ReadLine during release.
        ThreadPool.QueueUserWorkItem(_ =>
        {
            try
            {
                lock (_watchdogSync)
                {
                    var proc = _watchdogProcess;
                    if (!_watchdogArmed || proc == null || proc.HasExited)
                    {
                        _watchdogArmed = false;
                        return;
                    }
                    _watchdogArmed = false;
                    proc.StandardInput.WriteLine("RELEASED");
                    proc.StandardInput.Flush();
                    _ = proc.StandardOutput.ReadLine();
                }
            }
            catch { }
        });
    }

    void StopWatchdog(int waitMs = 500)
    {
        Process? proc;
        lock (_watchdogSync)
        {
            proc = _watchdogProcess;
            _watchdogProcess = null;
            _watchdogArmed = false;
            if (proc == null) return;
            try
            {
                if (!proc.HasExited)
                {
                    proc.StandardInput.WriteLine("EXIT");
                    proc.StandardInput.Flush();
                    proc.StandardInput.Close();
                    if (!proc.WaitForExit(waitMs))
                        proc.Kill();
                }
            }
            catch { }
            finally { proc.Dispose(); }
        }
    }

    static Process StartWatchdogProcess(int parentPid)
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!)
        {
            UseShellExecute = false,
            RedirectStandardInput = true,
            RedirectStandardOutput = true,
            StandardOutputEncoding = Encoding.UTF8,
            CreateNoWindow = true
        };
        if (Path.GetFileName(start.FileName).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase))
            start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add(ChildArgument);
        start.ArgumentList.Add(parentPid.ToString());
        return Process.Start(start) ?? throw new InvalidOperationException("Unable to start FrameHold watchdog.");
    }

    internal static int RunWatchdog(string[] args)
    {
        if (args.Length < 1 || !int.TryParse(args[0], out int parentPid) || parentPid <= 0)
            return 2;
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected)
            return 2;

        Console.OutputEncoding = Encoding.UTF8;
        nint parentHandle = Native.OpenProcess(Native.ProcessSynchronize, false, (uint)parentPid);
        if (parentHandle == 0)
            return 2;

        int activeHold = 0;
        int cleanExit = 0;
        int recovered = 0;
        using var done = new ManualResetEventSlim(false);

        void TriggerCrashRecovery(string source)
        {
            if (Interlocked.CompareExchange(ref cleanExit, 0, 0) != 0) return;
            if (Interlocked.Exchange(ref activeHold, 0) == 1 && Interlocked.Exchange(ref recovered, 1) == 0)
            {
                try
                {
                    SendRightMouseInput(down: false);
                    AppLogger.Warn($"FrameHold watchdog released VK_RBUTTON after abnormal parent exit ({source}, parentPid={parentPid})");
                }
                catch (Exception ex)
                {
                    AppLogger.Error("FrameHold watchdog failed to release VK_RBUTTON", ex);
                }
            }
            done.Set();
        }

        var parentWaiter = new Thread(() =>
        {
            Native.WaitForSingleObject(parentHandle, uint.MaxValue);
            TriggerCrashRecovery("parent_exit");
        })
        { IsBackground = true, Name = "FrameHold-Watchdog-ParentWait" };
        parentWaiter.Start();

        try
        {
            while (!done.IsSet)
            {
                string? line = Console.ReadLine();
                if (line == null)
                {
                    TriggerCrashRecovery("stdin_eof");
                    break;
                }
                string trimmed = line.Trim();
                if (trimmed.StartsWith("HOLD", StringComparison.Ordinal))
                {
                    Interlocked.Exchange(ref activeHold, 1);
                    Console.WriteLine("OK");
                    Console.Out.Flush();
                }
                else if (trimmed == "RELEASED")
                {
                    Interlocked.Exchange(ref activeHold, 0);
                    Console.WriteLine("OK");
                    Console.Out.Flush();
                }
                else if (trimmed == "EXIT")
                {
                    Interlocked.Exchange(ref activeHold, 0);
                    Interlocked.Exchange(ref cleanExit, 1);
                    Console.WriteLine("OK");
                    Console.Out.Flush();
                    done.Set();
                    break;
                }
            }
            return 0;
        }
        finally
        {
            Native.CloseHandle(parentHandle);
        }
    }

    internal void SimulateSessionSwitchForTest(SessionSwitchReason reason) =>
        OnSessionSwitch(null, new SessionSwitchEventArgs(reason));

    internal static nint MakeLParamForTest(int x, int y) => MakeLParam(x, y);

    internal bool IsHookInstalledForTest
    {
        get { lock (_sync) return _hookState == HookInstallState.Installed; }
    }

    internal bool IsWatchdogRunningForTest
    {
        get { lock (_watchdogSync) return _watchdogProcess is { HasExited: false }; }
    }

    internal static int RunVerify(string[] args) => FrameHoldSelfTest.Run(args);

    delegate nint LowLevelKeyboardProc(int nCode, nint wParam, nint lParam);

    [StructLayout(LayoutKind.Sequential)]
    struct KbdLlHookStruct
    {
        public uint vkCode;
        public uint scanCode;
        public uint flags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct TitleBarInfo
    {
        public int cbSize;
        public Native.Rect rcTitleBar;
        [MarshalAs(UnmanagedType.ByValArray, SizeConst = 6)]
        public uint[] rgstate;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GuiThreadInfo
    {
        public int cbSize;
        public uint flags;
        public nint hwndActive;
        public nint hwndFocus;
        public nint hwndCapture;
        public nint hwndMenuOwner;
        public nint hwndMoveSize;
        public nint hwndCaret;
        public Native.Rect rcCaret;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Input
    {
        public uint type;
        public InputUnion u;
    }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MouseInput mi;
        [FieldOffset(0)] public KeybdInput ki;
        [FieldOffset(0)] public HardwareInput hi;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseInput
    {
        public int dx;
        public int dy;
        public uint mouseData;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct KeybdInput
    {
        public ushort wVk;
        public ushort wScan;
        public uint dwFlags;
        public uint time;
        public nuint dwExtraInfo;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct HardwareInput
    {
        public uint uMsg;
        public ushort wParamL;
        public ushort wParamH;
    }

    [DllImport("user32.dll", SetLastError = true)]
    static extern nint SetWindowsHookExW(int idHook, LowLevelKeyboardProc lpfn, nint hMod, uint dwThreadId);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool UnhookWindowsHookEx(nint hhk);

    [DllImport("user32.dll")]
    static extern nint CallNextHookEx(nint hhk, int nCode, nint wParam, nint lParam);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool PostThreadMessageW(uint idThread, uint msg, nint wParam, nint lParam);

    [DllImport("kernel32.dll")]
    static extern uint GetCurrentThreadId();

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    static extern short GetAsyncKeyState(int vKey);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetCursorPos(out Native.Point lpPoint);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool SetCursorPos(int x, int y);

    [DllImport("user32.dll")]
    static extern nint WindowFromPoint(Native.Point point);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetTitleBarInfo(nint hwnd, ref TitleBarInfo pti);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetGUIThreadInfo(uint idThread, ref GuiThreadInfo pgui);

    [DllImport("user32.dll", SetLastError = true)]
    static extern uint SendInput(uint cInputs, [In] Input[] pInputs, int cbSize);
}

static class FrameHoldSelfTest
{
    const int VkRButton = 0x02;
    const uint InputMouse = 0;
    const uint InputKeyboard = 1;
    const uint MouseEventfRightDown = 0x0008;
    const uint MouseEventfRightUp = 0x0010;
    const uint KeyEventfKeyUp = 0x0002;
    const uint WmNcHitTest = 0x0084;
    const nint HtCaption = 2;
    const int SwMinimize = 6;
    const int SwMaximize = 3;
    const int SwRestore = 9;
    const uint GuiInMenuMode = 0x00000004;

    sealed record TestCaseResult(string Id, bool Passed, string Detail);

    internal static int Run(string[] args)
    {
        if (args is ["--hold-and-crash", var hwndArg, var pidArg]
            && long.TryParse(hwndArg, out long hwndVal)
            && uint.TryParse(pidArg, out uint pidVal))
        {
            nint hwnd = (nint)hwndVal;
            using var session = new FrameHoldSession(
                targetFinder: () => (hwnd, pidVal),
                enableHook: false,
                enableWatchdog: true);
            session.SetEnabled(true);
            if (!session.TryActivate())
            {
                Console.Error.WriteLine($"Activate failed: {session.CurrentStatus.ReasonCode} {session.CurrentStatus.Message}");
                return 3;
            }
            Console.WriteLine("HOLDING");
            Console.Out.Flush();
            Thread.Sleep(30000);
            return 0;
        }

        if (args is ["--watchdog-idle-crash", var hwndArg2, var pidArg2]
            && long.TryParse(hwndArg2, out long hwndVal2)
            && uint.TryParse(pidArg2, out uint pidVal2))
        {
            nint hwnd = (nint)hwndVal2;
            using var session = new FrameHoldSession(
                targetFinder: () => (hwnd, pidVal2),
                enableHook: false,
                enableWatchdog: true);
            session.SetEnabled(true);
            WaitUntil(() => session.IsWatchdogRunningForTest, 2000);
            Console.WriteLine("ARMED_IDLE");
            Console.Out.Flush();
            Thread.Sleep(30000);
            return 0;
        }

        if (args is ["--run-suite", var h1Arg, var p1Arg, var h2Arg, var p2Arg, var h3Arg, var p3Arg, var hungArg, var hungPidArg]
            && long.TryParse(h1Arg, out long h1) && uint.TryParse(p1Arg, out uint p1)
            && long.TryParse(h2Arg, out long h2) && uint.TryParse(p2Arg, out uint p2)
            && long.TryParse(h3Arg, out long h3) && uint.TryParse(p3Arg, out uint p3)
            && long.TryParse(hungArg, out long hHung) && uint.TryParse(hungPidArg, out uint pHung))
        {
            return RunSuite((nint)h1, p1, (nint)h2, p2, (nint)h3, p3, (nint)hHung, pHung);
        }

        return 2;
    }

    static int RunSuite(nint hwnd1, uint pid1, nint hwnd2, uint pid2, nint hwnd3, uint pid3, nint hungHwnd, uint hungPid)
    {
        var results = new List<TestCaseResult>();
        void Record(string id, bool ok, string detail) => results.Add(new TestCaseResult(id, ok, detail));

        // FH-01: Default settings, backward-compatible JSON, TryParse 2-arg reflection, initial Disabled state
        try
        {
            string tempDir = Path.Combine(Path.GetTempPath(), "ptviewscale-fh01-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(tempDir);
            string oldJson = """{"Width":1920,"Height":270,"MinimizeToTray":true,"Language":"en","ToggleHotkey":"Ctrl+Alt+Z","RestoreHotkey":"Ctrl+Alt+R"}""";
            var parsedOld = System.Text.Json.JsonSerializer.Deserialize<ViewportSession.SavedSettings>(oldJson)!;
            var tryParse2 = typeof(HotkeyBinding).GetMethod("TryParse", BindingFlags.NonPublic | BindingFlags.Static)!;
            object?[] tpArgs = ["Ctrl+Alt+Z", null];
            bool tpOk = (bool)tryParse2.Invoke(null, tpArgs)!;
            bool fhParseOk = HotkeyBinding.TryParseFrameHold("`", out var fhDefault) && fhDefault == HotkeyBinding.DefaultFrameHold;
            var normConflict = HotkeyBinding.NormalizeFrameHold("Ctrl+Alt+Z", HotkeyBinding.DefaultToggle, HotkeyBinding.DefaultRestore);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            bool ok = !parsedOld.FrameHoldEnabled
                && parsedOld.FrameHoldHotkey == null
                && tpOk
                && fhParseOk
                && normConflict == HotkeyBinding.DefaultFrameHold
                && s.State == FrameHoldState.Disabled;
            Directory.Delete(tempDir, true);
            Record("FH-01", ok, ok ? "Defaults, old JSON, TryParse reflection, Disabled state verified" : "FH-01 assertion failed");
        }
        catch (Exception ex) { Record("FH-01", false, ex.Message); }

        // FH-02: Enable/Disable lifecycle & clean resource release
        try
        {
            FocusWindow(hwnd1);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: true, enableWatchdog: true);
            s.SetEnabled(true);
            bool enabledOk = WaitUntil(() => s.State == FrameHoldState.Ready && s.IsHookInstalledForTest && s.IsWatchdogRunningForTest, 5000);
            var stOn = s.State;
            bool hookOn = s.IsHookInstalledForTest;
            bool wdOn = s.IsWatchdogRunningForTest;
            s.SetEnabled(false);
            bool disabledOk = s.State == FrameHoldState.Disabled
                && WaitUntil(() => !s.IsHookInstalledForTest && !s.IsWatchdogRunningForTest, 5000);
            Record("FH-02", enabledOk && disabledOk, $"enabledOk={enabledOk} (state={stOn},hook={hookOn},wd={wdOn}), disabledOk={disabledOk}");
        }
        catch (Exception ex) { Record("FH-02", false, ex.Message); }

        // FH-03: Missing target & multiple targets
        try
        {
            using var sMissing = new FrameHoldSession(() => (0, 0), enableHook: false, enableWatchdog: false);
            sMissing.SetEnabled(true);
            bool missingOk = sMissing.State == FrameHoldState.Unavailable && sMissing.CurrentStatus.ReasonCode == "target_not_found";

            using var sMulti = new FrameHoldSession(() => throw new InvalidOperationException("Multiple windows"), enableHook: false, enableWatchdog: false);
            sMulti.SetEnabled(true);
            bool multiOk = sMulti.State == FrameHoldState.Unavailable && sMulti.CurrentStatus.ReasonCode == "multiple_targets";
            Record("FH-03", missingOk && multiOk, $"missingOk={missingOk}, multiOk={multiOk}");
        }
        catch (Exception ex) { Record("FH-03", false, ex.Message); }

        // FH-04: Minimized window rejected
        try
        {
            Native.ShowWindow(hwnd1, SwMinimize);
            Thread.Sleep(120);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool ok = s.State == FrameHoldState.Unavailable && s.CurrentStatus.ReasonCode == "target_minimized" && !s.TryActivate();
            Native.ShowWindow(hwnd1, SwRestore);
            Thread.Sleep(120);
            Record("FH-04", ok, $"state={s.State}, reason={s.CurrentStatus.ReasonCode}");
        }
        catch (Exception ex) { Native.ShowWindow(hwnd1, SwRestore); Record("FH-04", false, ex.Message); }

        // FH-05: Borderless / no WS_CAPTION rejected
        long origStyle = Native.WindowLong(hwnd1, -16);
        try
        {
            Native.SetWindowLongPtrChecked(hwnd1, -16, origStyle & ~Native.WsCaption);
            Native.SetWindowPos(hwnd1, 0, 0, 0, 0, 0, Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate | Native.SwpFrameChanged);
            Thread.Sleep(80);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool ok = s.State == FrameHoldState.Unavailable && s.CurrentStatus.ReasonCode == "target_not_windowed" && !s.TryActivate();
            Record("FH-05", ok, $"state={s.State}, reason={s.CurrentStatus.ReasonCode}");
        }
        catch (Exception ex) { Record("FH-05", false, ex.Message); }
        finally
        {
            Native.SetWindowLongPtrChecked(hwnd1, -16, origStyle);
            Native.SetWindowPos(hwnd1, 0, 0, 0, 0, 0, Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate | Native.SwpFrameChanged);
            Thread.Sleep(80);
        }

        // FH-06: Viewport Scaling conflict blocks activation & releases active hold
        try
        {
            FocusWindow(hwnd1);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            s.SetViewportConflict(true);
            bool blocked = s.State == FrameHoldState.Unavailable && s.CurrentStatus.ReasonCode == "viewport_conflict" && !s.TryActivate();
            s.SetViewportConflict(false);
            bool activated = s.TryActivate();
            s.SetViewportConflict(true);
            bool released = !s.IsHolding && s.State == FrameHoldState.Unavailable && (GetAsyncKeyState(VkRButton) & 0x8000) == 0;
            Record("FH-06", blocked && activated && released, $"blocked={blocked}, activated={activated}, released={released}");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-06", false, ex.Message); }

        // FH-07: Target not foreground on activation
        try
        {
            FocusWindow(hwnd2);
            GetCursorPos(out var beforePt);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool passiveReady = s.State == FrameHoldState.Ready;
            bool activated = s.TryActivate();
            GetCursorPos(out var afterPt);
            bool ok = passiveReady && !activated && s.CurrentStatus.ReasonCode == "target_not_foreground"
                && Math.Abs(beforePt.X - afterPt.X) <= 2 && Math.Abs(beforePt.Y - afterPt.Y) <= 2;
            Record("FH-07", ok, $"passiveReady={passiveReady}, activated={activated}, reason={s.CurrentStatus.ReasonCode}, before=({beforePt.X},{beforePt.Y}), after=({afterPt.X},{afterPt.Y})");
        }
        catch (Exception ex) { Record("FH-07", false, ex.Message); }

        // FH-08: User physically holding VK_RBUTTON blocks activation
        try
        {
            FocusWindow(hwnd1);
            Native.GetClientRect(hwnd1, out var cr8);
            var pt8 = new Native.Point { X = (cr8.Right - cr8.Left) / 2, Y = (cr8.Bottom - cr8.Top) / 2 };
            Native.ClientToScreen(hwnd1, ref pt8);
            SetCursorPos(pt8.X, pt8.Y);
            Thread.Sleep(30);
            SendRightMouse(true);
            Thread.Sleep(40);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool activated = s.TryActivate();
            bool ok = !activated && s.CurrentStatus.ReasonCode == "rbutton_held";
            Record("FH-08", ok, $"activated={activated}, reason={s.CurrentStatus.ReasonCode}");
        }
        catch (Exception ex) { Record("FH-08", false, ex.Message); }
        finally { SendRightMouse(false); Thread.Sleep(40); }

        // FH-09: Title-bar targeting normal window + WindowFromPoint + WM_NCHITTEST == HTCAPTION
        try
        {
            FocusWindow(hwnd1);
            bool found = FrameHoldSession.TryFindTitleBarPoint(hwnd1, out var pt);
            nint wfp = WindowFromPoint(pt);
            nint lp = FrameHoldSession.MakeLParamForTest(pt.X, pt.Y);
            Native.SendMessageTimeoutW(hwnd1, WmNcHitTest, 0, lp, Native.SmtoAbortIfHung, 200, out nint hit);
            bool ok = found && wfp == hwnd1 && hit == HtCaption;
            Record("FH-09", ok, $"found={found}, pt=({pt.X},{pt.Y}), wfpMatch={wfp == hwnd1}, hit={hit}");
        }
        catch (Exception ex) { Record("FH-09", false, ex.Message); }

        // FH-10: Occluded title bar rejected
        Native.GetWindowRect(hwnd2, out var origRect2);
        try
        {
            Native.GetWindowRect(hwnd1, out var r1);
            Native.SetWindowPos(hwnd2, -1 /* HWND_TOPMOST */, r1.Left, r1.Top, r1.Right - r1.Left, 120, Native.SwpNoActivate);
            Thread.Sleep(80);
            bool found = FrameHoldSession.TryFindTitleBarPoint(hwnd1, out _);
            Record("FH-10", !found, $"occludedFound={found}");
        }
        catch (Exception ex) { Record("FH-10", false, ex.Message); }
        finally
        {
            Native.SetWindowPos(hwnd2, -2 /* HWND_NOTOPMOST */, origRect2.Left, origRect2.Top, origRect2.Right - origRect2.Left, origRect2.Bottom - origRect2.Top, Native.SwpNoActivate);
            Thread.Sleep(80);
        }

        // FH-11: Maximized window title-bar targeting
        try
        {
            FocusWindow(hwnd1);
            Native.ShowWindow(hwnd1, SwMaximize);
            Thread.Sleep(120);
            bool found = FrameHoldSession.TryFindTitleBarPoint(hwnd1, out var pt);
            nint mon = Native.MonitorFromWindow(hwnd1, 2);
            var mi = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
            Native.GetMonitorInfo(mon, ref mi);
            bool inWork = pt.X >= mi.work.Left && pt.X < mi.work.Right && pt.Y >= mi.work.Top && pt.Y < mi.work.Bottom;
            bool ok = found && inWork && WindowFromPoint(pt) == hwnd1;
            Record("FH-11", ok, $"found={found}, inWork={inWork}, pt=({pt.X},{pt.Y})");
        }
        catch (Exception ex) { Record("FH-11", false, ex.Message); }
        finally { Native.ShowWindow(hwnd1, SwRestore); Thread.Sleep(120); }

        // FH-12: Multi-monitor / negative coordinate LPARAM packing
        try
        {
            nint lp = FrameHoldSession.MakeLParamForTest(-800, -200);
            short x = unchecked((short)(lp.ToInt64() & 0xFFFF));
            short y = unchecked((short)((lp.ToInt64() >> 16) & 0xFFFF));
            bool ok = x == -800 && y == -200;
            Record("FH-12", ok, $"unpacked=({x},{y})");
        }
        catch (Exception ex) { Record("FH-12", false, ex.Message); }

        // FH-13: Happy path activation + release + cursor restore + no stuck system menu
        try
        {
            FocusWindow(hwnd1);
            Native.GetClientRect(hwnd1, out var cr);
            var clientPt = new Native.Point { X = (cr.Right - cr.Left) / 2, Y = (cr.Bottom - cr.Top) / 2 };
            Native.ClientToScreen(hwnd1, ref clientPt);
            SetCursorPos(clientPt.X, clientPt.Y);
            GetCursorPos(out var preActivatePt);
            nint fgBeforeActivate = GetForegroundWindow();

            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool activated = s.TryActivate();
            bool rDown = (GetAsyncKeyState(VkRButton) & 0x8000) != 0;
            GetCursorPos(out var duringPt);
            bool movedToBar = duringPt.Y < preActivatePt.Y;
            nint fgBeforeRelease = GetForegroundWindow();
            s.EmergencyRestore();
            GetCursorPos(out var afterPt);
            nint fgAfterRelease = GetForegroundWindow();
            Thread.Sleep(60);
            bool rUp = (GetAsyncKeyState(VkRButton) & 0x8000) == 0;
            bool cursorRestored = Math.Abs(afterPt.X - preActivatePt.X) <= 2 && Math.Abs(afterPt.Y - preActivatePt.Y) <= 2;
            uint tid1 = Native.GetWindowThreadProcessId(hwnd1, out _);
            var gui = new GuiThreadInfo { cbSize = Marshal.SizeOf<GuiThreadInfo>() };
            bool noMenu = !GetGUIThreadInfo(tid1, ref gui) || (gui.flags & GuiInMenuMode) == 0;
            bool ok = activated && rDown && movedToBar && rUp && cursorRestored && noMenu && s.State == FrameHoldState.Ready;
            Record("FH-13", ok,
                $"activated={activated}, rDown={rDown}, movedToBar={movedToBar}, rUp={rUp}, cursorRestored={cursorRestored}, noMenu={noMenu}, " +
                $"client=({clientPt.X},{clientPt.Y}), pre=({preActivatePt.X},{preActivatePt.Y}), during=({duringPt.X},{duringPt.Y}), after=({afterPt.X},{afterPt.Y}), " +
                $"fgMatch=({fgBeforeActivate == hwnd1},{fgBeforeRelease == hwnd1},{fgAfterRelease == hwnd1})");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-13", false, ex.Message); }

        // FH-14: Cursor NOT restored on release if game lost foreground
        try
        {
            FocusWindow(hwnd1);
            Native.GetClientRect(hwnd1, out var cr);
            var clientPt = new Native.Point { X = (cr.Right - cr.Left) / 2, Y = (cr.Bottom - cr.Top) / 2 };
            Native.ClientToScreen(hwnd1, ref clientPt);
            SetCursorPos(clientPt.X, clientPt.Y);
            Thread.Sleep(30);

            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool activated = s.TryActivate();
            GetCursorPos(out var barPt);
            FocusWindow(hwnd2);
            bool released = WaitUntil(() => !s.IsHolding && (GetAsyncKeyState(VkRButton) & 0x8000) == 0, 2500);
            GetCursorPos(out var afterPt);
            bool notSnappedBack = Math.Abs(afterPt.X - clientPt.X) > 5 || Math.Abs(afterPt.Y - clientPt.Y) > 5 || afterPt.Y == barPt.Y;
            bool ok = activated && released && notSnappedBack && (GetAsyncKeyState(VkRButton) & 0x8000) == 0;
            Record("FH-14", ok, $"activated={activated}, released={released}, notSnappedBack={notSnappedBack}");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-14", false, ex.Message); }

        // FH-15: Auto-release triggers (minimize, style change, hotkey change, disable, target closed)
        try
        {
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);

            // 1) Minimize
            FocusWindow(hwnd1);
            bool a1 = s.TryActivate();
            Native.ShowWindow(hwnd1, SwMinimize);
            bool r1 = WaitUntil(() => !s.IsHolding, 2000);
            Native.ShowWindow(hwnd1, SwRestore);
            Thread.Sleep(100);

            // 2) Style change
            FocusWindow(hwnd1);
            bool a2 = s.TryActivate();
            Native.SetWindowLongPtrChecked(hwnd1, -16, origStyle & ~Native.WsCaption);
            bool r2 = WaitUntil(() => !s.IsHolding, 2000);
            Native.SetWindowLongPtrChecked(hwnd1, -16, origStyle);
            Native.SetWindowPos(hwnd1, 0, 0, 0, 0, 0, Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate | Native.SwpFrameChanged);
            Thread.Sleep(80);

            // 3) Hotkey change
            FocusWindow(hwnd1);
            bool a3 = s.TryActivate();
            s.SetHotkey(new HotkeyBinding(0, 0x77, "F8"));
            bool r3 = !s.IsHolding;

            // 4) Disable
            FocusWindow(hwnd1);
            bool a4 = s.TryActivate();
            s.SetEnabled(false);
            bool r4 = !s.IsHolding && s.State == FrameHoldState.Disabled;

            // 5) Target closed / process exited (using disposable hwnd3 / pid3)
            using var s3 = new FrameHoldSession(() => (hwnd3, pid3), enableHook: false, enableWatchdog: false);
            s3.SetEnabled(true);
            FocusWindow(hwnd3);
            bool a5 = s3.TryActivate();
            using (var p3 = Process.GetProcessById((int)pid3))
                p3.Kill(entireProcessTree: true);
            bool r5 = WaitUntil(() => !s3.IsHolding, 2000);

            bool ok = a1 && r1 && a2 && r2 && a3 && r3 && a4 && r4 && a5 && r5 && (GetAsyncKeyState(VkRButton) & 0x8000) == 0;
            Record("FH-15", ok, $"min={a1 && r1}, style={a2 && r2}, hotkey={a3 && r3}, disable={a4 && r4}, close={a5 && r5} (a5={a5},r5={r5})");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-15", false, ex.Message); }

        // FH-16: Scoped WH_KEYBOARD_LL hotkey (does not steal in other apps, triggers on target, auto-repeat ignored)
        try
        {
            FocusWindow(hwnd1);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: true, enableWatchdog: false);
            s.SetEnabled(true);
            bool hookReady = WaitUntil(() => s.IsHookInstalledForTest && s.State == FrameHoldState.Ready, 3000);

            // Press ` while hwnd2 (other app) is foreground -> must NOT activate
            FocusWindow(hwnd2);
            SendKey(0xC0, 0x29, down: true);
            SendKey(0xC0, 0x29, down: false);
            Thread.Sleep(150);
            bool notStolen = !s.IsHolding;

            // Press ` while hwnd1 (target) is foreground, including auto-repeat keydown -> activates ONCE
            FocusWindow(hwnd1);
            SendKey(0xC0, 0x29, down: true);
            Thread.Sleep(60);
            SendKey(0xC0, 0x29, down: true); // auto-repeat
            Thread.Sleep(60);
            SendKey(0xC0, 0x29, down: false);
            bool activated = WaitUntil(() => s.State == FrameHoldState.Holding, 2500);

            // Second press releases
            SendKey(0xC0, 0x29, down: true);
            SendKey(0xC0, 0x29, down: false);
            bool released = WaitUntil(() => !s.IsHolding && (GetAsyncKeyState(VkRButton) & 0x8000) == 0, 2500);

            Record("FH-16", hookReady && notStolen && activated && released, $"hookReady={hookReady}, notStolen={notStolen}, activated={activated}, released={released}");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-16", false, ex.Message); }

        // FH-17: Lifecycle logging without keystroke logging
        try
        {
            string logText = File.Exists(AppLogger.LogFilePath) ? File.ReadAllText(AppLogger.LogFilePath) : "";
            bool hasLifecycle = logText.Contains("FrameHold enabled", StringComparison.Ordinal)
                && logText.Contains("FrameHold activated", StringComparison.Ordinal)
                && logText.Contains("FrameHold released", StringComparison.Ordinal);
            bool noKeystrokeSpam = !logText.Contains("vkCode", StringComparison.OrdinalIgnoreCase);
            Record("FH-17", hasLifecycle && noKeystrokeSpam, $"hasLifecycle={hasLifecycle}, noKeystrokeSpam={noKeystrokeSpam}");
        }
        catch (Exception ex) { Record("FH-17", false, ex.Message); }

        // FH-30: Persisted preset + legacy settings + restart/no-auto-hold round trip
        try
        {
            string settingsFile = ViewportSession.SettingsPath;
            string appData = Path.GetDirectoryName(settingsFile)!;
            string? backupJson = File.Exists(settingsFile) ? File.ReadAllText(settingsFile) : null;
            try
            {
                var customPt = new List<ViewportSession.PtProfile> { new("UltraWide", 2560, 720) };
                var customVal = new List<ViewportSession.ValProfile> { new("Stretched", 1440, 1080, 144) };
                var saved = new ViewportSession.SavedSettings(
                    Width: 1920,
                    Height: 270,
                    MinimizeToTray: true,
                    Language: "vi",
                    ToggleHotkey: "Ctrl+Shift+Z",
                    RestoreHotkey: "Ctrl+Shift+R",
                    PtProfiles: customPt,
                    ValProfiles: customVal,
                    CustomGameProcess: "MyGame",
                    CustomGameMode: "display",
                    CustomWidth: 1600,
                    CustomHeight: 900,
                    FrameHoldEnabled: true,
                    FrameHoldHotkey: "F8");
                ViewportSession.SaveSettings(saved);
                var reloaded = ViewportSession.LoadSettings();
                bool presetPreserved = reloaded.Width == 1920
                    && reloaded.Height == 270
                    && reloaded.ToggleHotkey == "Ctrl+Shift+Z"
                    && reloaded.RestoreHotkey == "Ctrl+Shift+R"
                    && reloaded.PtProfiles is [{ Name: "UltraWide", Width: 2560, Height: 720 }]
                    && reloaded.ValProfiles is [{ Name: "Stretched", Width: 1440, Height: 1080, Hz: 144 }]
                    && reloaded.CustomGameProcess == "MyGame"
                    && reloaded.CustomGameMode == "display"
                    && reloaded.CustomWidth == 1600
                    && reloaded.CustomHeight == 900
                    && reloaded.FrameHoldEnabled
                    && reloaded.FrameHoldHotkey == "F8";

                // Legacy JSON without FrameHold fields preserves presets and defaults FrameHold off
                Directory.CreateDirectory(appData);
                File.WriteAllText(settingsFile, """{"Width":1920,"Height":540,"Language":"en","ToggleHotkey":"Ctrl+Alt+Z","RestoreHotkey":"Ctrl+Alt+R","PtProfiles":[{"Name":"Legacy","Width":1920,"Height":540}]}""");
                var legacyReloaded = ViewportSession.LoadSettings();
                bool legacyOk = legacyReloaded.Width == 1920
                    && legacyReloaded.Height == 540
                    && legacyReloaded.PtProfiles is [{ Name: "Legacy", Width: 1920, Height: 540 }]
                    && !legacyReloaded.FrameHoldEnabled
                    && legacyReloaded.FrameHoldHotkey == HotkeyBinding.DefaultFrameHoldText;

                // Restarting with FrameHoldEnabled=true while target is foreground must enter Ready, NEVER auto-Holding
                FocusWindow(hwnd1);
                using var restarted = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
                HotkeyBinding.TryParseFrameHold(reloaded.FrameHoldHotkey, out var fhKey);
                restarted.SetHotkey(fhKey);
                restarted.SetEnabled(reloaded.FrameHoldEnabled);
                Thread.Sleep(150);
                bool noAutoHold = restarted.State == FrameHoldState.Ready
                    && !restarted.IsHolding
                    && (GetAsyncKeyState(VkRButton) & 0x8000) == 0;

                Record("FH-30", presetPreserved && legacyOk && noAutoHold,
                    $"presetPreserved={presetPreserved}, legacyOk={legacyOk}, noAutoHold={noAutoHold}");
            }
            finally
            {
                if (backupJson != null) File.WriteAllText(settingsFile, backupJson);
                else if (File.Exists(settingsFile)) File.Delete(settingsFile);
            }
        }
        catch (Exception ex) { Record("FH-30", false, ex.Message); }

        // FH-31: DPI / PerMonitorV2 & narrow window title-bar targeting
        try
        {
            FocusWindow(hwnd1);
            uint dpi = Native.GetDpiForWindow(hwnd1);
            Native.GetWindowRect(hwnd1, out var r1);
            Native.SetWindowPos(hwnd1, 0, r1.Left, r1.Top, 240, 180, Native.SwpNoZOrder | Native.SwpNoActivate);
            Thread.Sleep(60);
            bool narrowFound = FrameHoldSession.TryFindTitleBarPoint(hwnd1, out var pt);
            Native.SetWindowPos(hwnd1, 0, r1.Left, r1.Top, r1.Right - r1.Left, r1.Bottom - r1.Top, Native.SwpNoZOrder | Native.SwpNoActivate);
            bool ok = dpi >= 96 && narrowFound && WindowFromPoint(pt) == hwnd1;
            Record("FH-31", ok, $"dpi={dpi}, narrowFound={narrowFound}");
        }
        catch (Exception ex) { Record("FH-31", false, ex.Message); }

        // FH-32: Hung target window rejected without hanging caller
        try
        {
            using var s = new FrameHoldSession(() => (hungHwnd, hungPid), enableHook: false, enableWatchdog: false);
            var sw = Stopwatch.StartNew();
            s.SetEnabled(true);
            sw.Stop();
            bool ok = s.State == FrameHoldState.Unavailable && s.CurrentStatus.ReasonCode == "target_hung" && sw.ElapsedMilliseconds < 2000;
            Record("FH-32", ok, $"state={s.State}, reason={s.CurrentStatus.ReasonCode}, elapsedMs={sw.ElapsedMilliseconds}");
        }
        catch (Exception ex) { Record("FH-32", false, ex.Message); }

        // FH-33: Concurrent idempotent release
        try
        {
            int upCount = 0;
            FocusWindow(hwnd1);
            using var s = new FrameHoldSession(
                () => (hwnd1, pid1),
                enableHook: false,
                enableWatchdog: false,
                sendRightButtonOverride: down => { if (!down) Interlocked.Increment(ref upCount); });
            s.SetEnabled(true);
            bool activated = s.TryActivate();
            var tasks = new[]
            {
                Task.Run(() => s.EmergencyRestore()),
                Task.Run(() => s.SetViewportConflict(true)),
                Task.Run(() => s.SetEnabled(false)),
                Task.Run(() => s.Dispose())
            };
            Task.WaitAll(tasks);
            bool ok = activated && upCount == 1 && !s.IsHolding;
            Record("FH-33", ok, $"activated={activated}, upCount={upCount}");
        }
        catch (Exception ex) { Record("FH-33", false, ex.Message); }

        // FH-34: SessionSwitch lock/unlock
        try
        {
            FocusWindow(hwnd1);
            using var s = new FrameHoldSession(() => (hwnd1, pid1), enableHook: false, enableWatchdog: false);
            s.SetEnabled(true);
            bool activated = s.TryActivate();
            s.SimulateSessionSwitchForTest(SessionSwitchReason.SessionLock);
            bool lockedOut = !s.IsHolding && s.State == FrameHoldState.Unavailable && s.CurrentStatus.ReasonCode == "session_locked" && !s.TryActivate();
            s.SimulateSessionSwitchForTest(SessionSwitchReason.SessionUnlock);
            bool unlocked = s.State == FrameHoldState.Ready;
            Record("FH-34", activated && lockedOut && unlocked, $"activated={activated}, lockedOut={lockedOut}, unlocked={unlocked}");
        }
        catch (Exception ex) { SendRightMouse(false); Record("FH-34", false, ex.Message); }

        // FH-35: Hotkey customization & conflict rejection
        try
        {
            bool f8Ok = HotkeyBinding.TryParseFrameHold("F8", out var f8) && f8.VirtualKey == 0x77 && f8.Modifiers == 0;
            bool comboOk = HotkeyBinding.TryParseFrameHold("Ctrl+Shift+F8", out var combo) && combo.CanonicalText == "Ctrl+Shift+F8";
            var conflictToggle = HotkeyBinding.NormalizeFrameHold("Ctrl+Alt+Z", HotkeyBinding.DefaultToggle, HotkeyBinding.DefaultRestore);
            var conflictRestore = HotkeyBinding.NormalizeFrameHold("Ctrl+Alt+R", HotkeyBinding.DefaultToggle, HotkeyBinding.DefaultRestore);
            bool ok = f8Ok && comboOk && conflictToggle == HotkeyBinding.DefaultFrameHold && conflictRestore == HotkeyBinding.DefaultFrameHold;
            Record("FH-35", ok, $"f8Ok={f8Ok}, comboOk={comboOk}");
        }
        catch (Exception ex) { Record("FH-35", false, ex.Message); }

        Console.WriteLine(System.Text.Json.JsonSerializer.Serialize(results));
        return results.All(r => r.Passed) ? 0 : 1;
    }

    static void FocusWindow(nint hwnd)
    {
        if (GetForegroundWindow() == hwnd)
        {
            Thread.Sleep(40);
            return;
        }
        uint targetTid = Native.GetWindowThreadProcessId(hwnd, out _);
        nint fg = GetForegroundWindow();
        uint fgTid = fg != 0 ? Native.GetWindowThreadProcessId(fg, out _) : 0;
        uint curTid = GetCurrentThreadId();
        bool attachedFg = fgTid != 0 && fgTid != curTid && AttachThreadInput(curTid, fgTid, true);
        bool attachedTarget = targetTid != 0 && targetTid != curTid && targetTid != fgTid && AttachThreadInput(curTid, targetTid, true);
        try
        {
            BringWindowToTop(hwnd);
            SetForegroundWindow(hwnd);
        }
        finally
        {
            if (attachedTarget) AttachThreadInput(curTid, targetTid, false);
            if (attachedFg) AttachThreadInput(curTid, fgTid, false);
        }
        WaitUntil(() => GetForegroundWindow() == hwnd, 500);
        Thread.Sleep(40);
    }

    static bool WaitUntil(Func<bool> predicate, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (predicate()) return true;
            Thread.Sleep(40);
        }
        return predicate();
    }

    static void SendRightMouse(bool down)
    {
        var input = new Input
        {
            type = InputMouse,
            u = new InputUnion { mi = new MouseInput { dwFlags = down ? MouseEventfRightDown : MouseEventfRightUp } }
        };
        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    static void SendKey(ushort vk, ushort scan, bool down)
    {
        var input = new Input
        {
            type = InputKeyboard,
            u = new InputUnion
            {
                ki = new KeybdInput
                {
                    wVk = vk,
                    wScan = scan,
                    dwFlags = down ? 0u : KeyEventfKeyUp
                }
            }
        };
        SendInput(1, [input], Marshal.SizeOf<Input>());
    }

    [StructLayout(LayoutKind.Sequential)]
    struct GuiThreadInfo
    {
        public int cbSize;
        public uint flags;
        public nint hwndActive, hwndFocus, hwndCapture, hwndMenuOwner, hwndMoveSize, hwndCaret;
        public Native.Rect rcCaret;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct Input { public uint type; public InputUnion u; }

    [StructLayout(LayoutKind.Explicit)]
    struct InputUnion
    {
        [FieldOffset(0)] public MouseInput mi;
        [FieldOffset(0)] public KeybdInput ki;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MouseInput { public int dx, dy; public uint mouseData, dwFlags, time; public nuint dwExtraInfo; }

    [StructLayout(LayoutKind.Sequential)]
    struct KeybdInput { public ushort wVk, wScan; public uint dwFlags, time; public nuint dwExtraInfo; }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] static extern bool BringWindowToTop(nint hwnd);
    [DllImport("user32.dll")] static extern bool AttachThreadInput(uint idAttach, uint idAttachTo, bool fAttach);
    [DllImport("user32.dll")] static extern nint GetForegroundWindow();
    [DllImport("kernel32.dll")] static extern uint GetCurrentThreadId();
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
    [DllImport("user32.dll")] static extern bool GetCursorPos(out Native.Point lpPoint);
    [DllImport("user32.dll")] static extern bool SetCursorPos(int x, int y);
    [DllImport("user32.dll")] static extern nint WindowFromPoint(Native.Point point);
    [DllImport("user32.dll")] static extern bool GetGUIThreadInfo(uint idThread, ref GuiThreadInfo pgui);
    [DllImport("user32.dll")] static extern uint SendInput(uint cInputs, [In] Input[] pInputs, int cbSize);
}
