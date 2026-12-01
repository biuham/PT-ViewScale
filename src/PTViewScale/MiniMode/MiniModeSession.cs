using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Text.Json;
using System.Windows.Threading;

namespace PTViewScale.MiniMode;

/// <summary>
/// Resizes and optionally pins the actual Play Together (Steam) game window in-place
/// using standard Win32 window management APIs, with crash-safe watchdog recovery.
/// </summary>
public sealed class MiniModeSession : IDisposable
{
    public const string WatchdogArgument = "--mini-mode-watchdog";

    const int GwlExStyle = -20;
    const long WsExTopmost = 0x00000008L;
    const int SwShowNoActivate = 4;
    const int SwShowMinimized = 2;
    const uint SwpNoSize = 0x0001;
    const uint SwpNoMove = 0x0002;
    const uint SwpNoActivate = 0x0010;
    const uint SwpFrameChanged = 0x0020;
    const uint EventSystemMoveSizeStart = 0x000A;
    const uint EventSystemMoveSizeEnd = 0x000B;
    const uint WinEventOutOfContext = 0x0000;
    static readonly nint HwndTopMost = -1;
    static readonly nint HwndNoTopMost = -2;

    delegate void WinEventDelegate(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime);

    sealed record SavedWindowSnapshot(
        long Hwnd,
        uint Pid,
        string ProcessStartTimeUtc,
        string ClassName,
        int ShowCmd,
        int Flags,
        int MinX,
        int MinY,
        int MaxX,
        int MaxY,
        int NormalLeft,
        int NormalTop,
        int NormalRight,
        int NormalBottom,
        bool OriginalTopmost);

    sealed record WatchdogCommand(string Action, SavedWindowSnapshot? Snapshot = null);

    readonly Func<(nint Hwnd, uint Pid)> _targetFinder;
    readonly DispatcherTimer _timer;
    readonly WinEventDelegate _winEventDelegate;
    SavedWindowSnapshot? _snapshot;
    Process? _watchdog;
    nint _moveSizeHook;
    bool _isDragging;
    int _lastKnownLeft;
    int _lastKnownTop;
    bool _disposed;

    public MiniModeSession(Func<(nint Hwnd, uint Pid)>? targetFinder = null)
    {
        _targetFinder = targetFinder ?? ViewportSession.FindTarget;
        _winEventDelegate = OnWinEvent;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(500) };
        _timer.Tick += (_, _) => OnTick();
        CurrentStatus = MakeStatus(MiniModeState.Ready, null, null);
    }

    public MiniModeConfig Config { get; private set; } = new();
    public MiniModeStatus CurrentStatus { get; private set; }
    public bool IsActive => _snapshot != null;

    public event EventHandler<MiniModeStatus>? StatusChanged;
    public event EventHandler<MiniModeConfig>? ConfigChanged;

    public bool Activate()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_disposed) return false;
        if (_snapshot != null) return true;

        var (hwnd, pid) = _targetFinder();
        if (hwnd == 0 || pid == 0 || !IsWindow(hwnd))
        {
            Publish(MiniModeState.Unavailable, "target_not_found",
                Localization.T("Chưa tìm thấy cửa sổ Play Together.", "Play Together window not found."));
            return false;
        }

        string? startTimeUtc = Native.TryGetProcessStartTimeUtc(pid);
        string className = GetWindowClassName(hwnd);
        if (string.IsNullOrWhiteSpace(startTimeUtc))
        {
            Publish(MiniModeState.Error, "identity_failed",
                Localization.T("Không xác minh được tiến trình Play Together.", "Unable to verify Play Together process identity."));
            return false;
        }

        var wp = new WINDOWPLACEMENT { length = Marshal.SizeOf<WINDOWPLACEMENT>() };
        if (!GetWindowPlacement(hwnd, ref wp))
        {
            Publish(MiniModeState.Error, "placement_failed",
                Localization.T("Không đọc được vị trí cửa sổ Play Together.", "Unable to read Play Together window placement."));
            return false;
        }

        bool origTopmost = (GetWindowLongPtr(hwnd, GwlExStyle) & WsExTopmost) != 0;
        var snapshot = new SavedWindowSnapshot(
            Hwnd: hwnd,
            Pid: pid,
            ProcessStartTimeUtc: startTimeUtc,
            ClassName: className,
            ShowCmd: wp.showCmd,
            Flags: wp.flags,
            MinX: wp.ptMinPosition.X,
            MinY: wp.ptMinPosition.Y,
            MaxX: wp.ptMaxPosition.X,
            MaxY: wp.ptMaxPosition.Y,
            NormalLeft: wp.rcNormalPosition.Left,
            NormalTop: wp.rcNormalPosition.Top,
            NormalRight: wp.rcNormalPosition.Right,
            NormalBottom: wp.rcNormalPosition.Bottom,
            OriginalTopmost: origTopmost);

        // Arm crash-recovery watchdog BEFORE mutating the game window.
        StartWatchdog(snapshot);

        // If minimized, restore without stealing foreground so Win32 resize applies cleanly.
        if (wp.showCmd == SwShowMinimized || IsIconic(hwnd))
            ShowWindow(hwnd, SwShowNoActivate);

        var (reqW, reqH) = MiniModePlacement.ResolveTargetClientSize(Config);
        var (outerW, outerH) = MiniModePlacement.ComputeOuterSizeForClient(hwnd, reqW, reqH);
        var (allAreas, preferredArea) = MiniModePlacement.GetWorkAreas(hwnd);
        var (x, y, finalW, finalH) = MiniModePlacement.ComputeSmartPlacement(
            outerW, outerH, Config.SnapPosition, Config.SavedLeft, Config.SavedTop, Config.SavedMonitorId, allAreas, preferredArea);

        nint insertAfter = Config.AlwaysOnTop ? HwndTopMost : HwndNoTopMost;
        if (!SetWindowPos(hwnd, insertAfter, x, y, finalW, finalH, SwpNoActivate | SwpFrameChanged))
        {
            CancelWatchdog();
            Publish(MiniModeState.Error, "resize_failed",
                Localization.T("Windows từ chối thay đổi kích thước cửa sổ game.", "Windows rejected resizing the game window."));
            return false;
        }

        _snapshot = snapshot;
        _isDragging = false;
        if (GetWindowRect(hwnd, out var actualRect))
        {
            _lastKnownLeft = actualRect.Left;
            _lastKnownTop = actualRect.Top;
        }
        else
        {
            _lastKnownLeft = x;
            _lastKnownTop = y;
        }

        StartMoveSizeHook(pid);
        _timer.Start();
        PublishActiveStatus(reqW, reqH);
        return true;
    }

    public bool Restore()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_snapshot == null)
        {
            if (CurrentStatus.State != MiniModeState.Ready)
                Publish(MiniModeState.Ready, "restored", null);
            return true;
        }

        var snap = _snapshot;
        _snapshot = null;
        _isDragging = false;
        StopMoveSizeHook();
        _timer.Stop();

        bool ok = RestoreSnapshot(snap);
        CancelWatchdog();
        Publish(MiniModeState.Ready, ok ? "restored" : "target_exited", null);
        return ok;
    }

    public bool Toggle()
    {
        if (IsActive)
        {
            Restore();
            return false;
        }
        return Activate();
    }

    public void UpdateConfig(MiniModeConfig config, bool applyIfActive = true)
    {
        _timer.Dispatcher.VerifyAccess();
        ArgumentNullException.ThrowIfNull(config);
        if (_disposed) return;

        config = config with
        {
            SizePreset = Enum.IsDefined(config.SizePreset) ? config.SizePreset : MiniModeSizePreset.Medium,
            CustomWidth = Math.Clamp(config.CustomWidth, MiniModePlacement.MinWidth, MiniModePlacement.MaxWidth),
            CustomHeight = Math.Clamp(config.CustomHeight, MiniModePlacement.MinHeight, MiniModePlacement.MaxHeight),
            SnapPosition = Enum.IsDefined(config.SnapPosition) ? config.SnapPosition : MiniModeSnapPosition.BottomRight
        };

        var prev = Config;
        if (prev == config) return;
        Config = config;
        ConfigChanged?.Invoke(this, Config);

        if (applyIfActive && _snapshot != null)
        {
            nint hwnd = (nint)_snapshot.Hwnd;
            if (!VerifyWindowIdentity(_snapshot))
            {
                CleanupExitedTarget();
                return;
            }

            bool sizeChanged = prev.SizePreset != config.SizePreset
                || prev.CustomWidth != config.CustomWidth
                || prev.CustomHeight != config.CustomHeight;
            bool snapChanged = prev.SnapPosition != config.SnapPosition;
            bool pinChanged = prev.AlwaysOnTop != config.AlwaysOnTop;

            if (sizeChanged)
            {
                var (reqW, reqH) = MiniModePlacement.ResolveTargetClientSize(config);
                var (outerW, outerH) = MiniModePlacement.ComputeOuterSizeForClient(hwnd, reqW, reqH);
                var (allAreas, preferredArea) = MiniModePlacement.GetWorkAreas(hwnd);
                int curX = _lastKnownLeft;
                int curY = _lastKnownTop;
                if (GetWindowRect(hwnd, out var wr))
                {
                    curX = wr.Left;
                    curY = wr.Top;
                }
                var (x, y, finalW, finalH) = snapChanged || config.SnapPosition != MiniModeSnapPosition.LastPosition
                    ? MiniModePlacement.ComputeSmartPlacement(
                        outerW, outerH, config.SnapPosition, curX, curY, config.SavedMonitorId, allAreas, preferredArea)
                    : MiniModePlacement.ComputePlacement(outerW, outerH, curX, curY, allAreas, preferredArea);

                nint insertAfter = config.AlwaysOnTop ? HwndTopMost : HwndNoTopMost;
                SetWindowPos(hwnd, insertAfter, x, y, finalW, finalH, SwpNoActivate | SwpFrameChanged);
                if (GetWindowRect(hwnd, out var updated))
                {
                    _lastKnownLeft = updated.Left;
                    _lastKnownTop = updated.Top;
                }
                PublishActiveStatus(reqW, reqH);
            }
            else if (snapChanged)
            {
                ApplySnapPositionToActiveWindow(config.SnapPosition);
            }
            else if (pinChanged)
            {
                nint insertAfter = config.AlwaysOnTop ? HwndTopMost : HwndNoTopMost;
                SetWindowPos(hwnd, insertAfter, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);
                var (reqW, reqH) = MiniModePlacement.ResolveTargetClientSize(config);
                PublishActiveStatus(reqW, reqH);
            }
        }
    }

    public void SetSizePreset(MiniModeSizePreset preset) => UpdateConfig(Config with { SizePreset = preset });
    public void SetCustomSize(int width, int height) => UpdateConfig(Config with { SizePreset = MiniModeSizePreset.Custom, CustomWidth = width, CustomHeight = height });
    public void SetAlwaysOnTop(bool alwaysOnTop) => UpdateConfig(Config with { AlwaysOnTop = alwaysOnTop });
    public void SetMagneticSnap(bool enabled) => UpdateConfig(Config with { MagneticSnap = enabled }, applyIfActive: false);

    public void SetSnapPosition(MiniModeSnapPosition snapPosition)
    {
        _timer.Dispatcher.VerifyAccess();
        if (_disposed) return;
        var valid = Enum.IsDefined(snapPosition) ? snapPosition : MiniModeSnapPosition.BottomRight;
        if (Config.SnapPosition != valid)
        {
            UpdateConfig(Config with { SnapPosition = valid });
        }
        else if (_snapshot != null)
        {
            ApplySnapPositionToActiveWindow(valid);
        }
    }

    void ApplySnapPositionToActiveWindow(MiniModeSnapPosition snapPosition)
    {
        if (_snapshot == null) return;
        nint hwnd = (nint)_snapshot.Hwnd;
        if (!VerifyWindowIdentity(_snapshot))
        {
            CleanupExitedTarget();
            return;
        }
        if (IsIconic(hwnd))
            ShowWindow(hwnd, SwShowNoActivate);

        int outerW, outerH;
        if (GetWindowRect(hwnd, out var curRect) && curRect.Right > curRect.Left && curRect.Bottom > curRect.Top)
        {
            outerW = curRect.Right - curRect.Left;
            outerH = curRect.Bottom - curRect.Top;
        }
        else
        {
            var (reqW, reqH) = MiniModePlacement.ResolveTargetClientSize(Config);
            (outerW, outerH) = MiniModePlacement.ComputeOuterSizeForClient(hwnd, reqW, reqH);
        }

        var (allAreas, preferredArea) = MiniModePlacement.GetWorkAreas(hwnd);
        var (x, y, _, _) = MiniModePlacement.ComputeSmartPlacement(
            outerW, outerH, snapPosition, Config.SavedLeft, Config.SavedTop, Config.SavedMonitorId, allAreas, preferredArea);

        nint insertAfter = Config.AlwaysOnTop ? HwndTopMost : HwndNoTopMost;
        SetWindowPos(hwnd, insertAfter, x, y, 0, 0, SwpNoSize | SwpNoActivate);

        if (GetWindowRect(hwnd, out var moved))
        {
            _lastKnownLeft = moved.Left;
            _lastKnownTop = moved.Top;
            string? monId = MiniModePlacement.TryGetWorkAreaForWindow(hwnd, out var area) ? area.MonitorId : Config.SavedMonitorId;
            if (snapPosition != MiniModeSnapPosition.LastPosition)
            {
                // Preserve LastPosition memory when snapping to a fixed corner, only update monitor if unset.
                if (Config.SavedLeft == null || Config.SavedTop == null)
                {
                    Config = Config with { SavedLeft = moved.Left, SavedTop = moved.Top, SavedMonitorId = monId };
                    ConfigChanged?.Invoke(this, Config);
                }
            }
            else if (Config.SavedLeft != moved.Left || Config.SavedTop != moved.Top || Config.SavedMonitorId != monId)
            {
                Config = Config with { SavedLeft = moved.Left, SavedTop = moved.Top, SavedMonitorId = monId };
                ConfigChanged?.Invoke(this, Config);
            }
        }
    }

    void StartMoveSizeHook(uint pid)
    {
        StopMoveSizeHook();
        if (pid == 0) return;
        try
        {
            _moveSizeHook = SetWinEventHook(
                EventSystemMoveSizeStart, EventSystemMoveSizeEnd,
                0, _winEventDelegate, pid, 0, WinEventOutOfContext);
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Mini Mode move/size hook skipped: {ex.Message}");
        }
    }

    void StopMoveSizeHook()
    {
        if (_moveSizeHook == 0) return;
        try { UnhookWinEvent(_moveSizeHook); }
        catch { }
        _moveSizeHook = 0;
    }

    void OnWinEvent(nint hWinEventHook, uint eventType, nint hwnd, int idObject, int idChild, uint dwEventThread, uint dwmsEventTime)
    {
        if (_disposed || _snapshot == null || hwnd != (nint)_snapshot.Hwnd) return;
        if (eventType == EventSystemMoveSizeStart)
        {
            _isDragging = true;
            return;
        }
        if (eventType == EventSystemMoveSizeEnd)
        {
            _isDragging = false;
            _timer.Dispatcher.BeginInvoke(HandleMoveSizeEnd);
        }
    }

    void HandleMoveSizeEnd()
    {
        if (_disposed || _snapshot == null) return;
        nint hwnd = (nint)_snapshot.Hwnd;
        if (!VerifyWindowIdentity(_snapshot))
        {
            CleanupExitedTarget();
            return;
        }
        if (IsIconic(hwnd) || !GetWindowRect(hwnd, out var wr)) return;

        int left = wr.Left;
        int top = wr.Top;
        int width = wr.Right - wr.Left;
        int height = wr.Bottom - wr.Top;
        string? monitorId = Config.SavedMonitorId;

        if (MiniModePlacement.TryGetWorkAreaForWindow(hwnd, out var area))
        {
            monitorId = area.MonitorId ?? monitorId;
            if (Config.MagneticSnap && width > 0 && height > 0)
            {
                var snapped = MiniModePlacement.ComputeMagneticSnap(left, top, width, height, area);
                if (snapped is (int sx, int sy))
                {
                    nint insertAfter = Config.AlwaysOnTop ? HwndTopMost : HwndNoTopMost;
                    if (SetWindowPos(hwnd, insertAfter, sx, sy, 0, 0, SwpNoSize | SwpNoActivate) &&
                        GetWindowRect(hwnd, out var after))
                    {
                        left = after.Left;
                        top = after.Top;
                    }
                    else
                    {
                        left = sx;
                        top = sy;
                    }
                }
            }
        }

        _lastKnownLeft = left;
        _lastKnownTop = top;
        if (Config.SavedLeft != left || Config.SavedTop != top || Config.SavedMonitorId != monitorId)
        {
            Config = Config with { SavedLeft = left, SavedTop = top, SavedMonitorId = monitorId };
            ConfigChanged?.Invoke(this, Config);
        }
    }

    void OnTick()
    {
        if (_snapshot == null)
        {
            _timer.Stop();
            return;
        }

        if (!VerifyWindowIdentity(_snapshot))
        {
            CleanupExitedTarget();
            return;
        }

        if (_isDragging) return;

        // Remember manual drag position without ever pulling the window back.
        nint hwnd = (nint)_snapshot.Hwnd;
        if (!IsIconic(hwnd) && GetWindowRect(hwnd, out var wr))
        {
            if (Math.Abs(wr.Left - _lastKnownLeft) >= 4 || Math.Abs(wr.Top - _lastKnownTop) >= 4)
            {
                _lastKnownLeft = wr.Left;
                _lastKnownTop = wr.Top;
                string? monId = MiniModePlacement.TryGetWorkAreaForWindow(hwnd, out var area) ? area.MonitorId : Config.SavedMonitorId;
                Config = Config with { SavedLeft = wr.Left, SavedTop = wr.Top, SavedMonitorId = monId };
                ConfigChanged?.Invoke(this, Config);
            }
        }
    }

    void CleanupExitedTarget()
    {
        _snapshot = null;
        _isDragging = false;
        StopMoveSizeHook();
        _timer.Stop();
        CancelWatchdog();
        Publish(MiniModeState.Ready, "target_exited", null);
    }

    void PublishActiveStatus(int reqW, int reqH)
    {
        if (_snapshot == null) return;
        nint hwnd = (nint)_snapshot.Hwnd;
        int outerW = 0, outerH = 0, clientW = 0, clientH = 0;
        if (GetWindowRect(hwnd, out var wr))
        {
            outerW = Math.Max(0, wr.Right - wr.Left);
            outerH = Math.Max(0, wr.Bottom - wr.Top);
        }
        if (GetClientRect(hwnd, out var cr))
        {
            clientW = Math.Max(0, cr.Right - cr.Left);
            clientH = Math.Max(0, cr.Bottom - cr.Top);
        }

        bool mismatch = clientW > 0 && clientH > 0
            && (Math.Abs(clientW - reqW) > 32 || Math.Abs(clientH - reqH) > 32);

        CurrentStatus = new MiniModeStatus(
            State: MiniModeState.Active,
            IsActive: true,
            TargetHwnd: hwnd,
            TargetPid: _snapshot.Pid,
            RequestedWidth: reqW,
            RequestedHeight: reqH,
            ActualOuterWidth: outerW,
            ActualOuterHeight: outerH,
            ActualClientWidth: clientW,
            ActualClientHeight: clientH,
            AlwaysOnTop: Config.AlwaysOnTop,
            SizeMismatchWarning: mismatch,
            ReasonCode: mismatch ? "size_clamped_by_game" : null,
            Message: mismatch
                ? Localization.T(
                    $"Game chỉ chấp nhận kích thước thực tế {clientW}×{clientH} (yêu cầu {reqW}×{reqH}).",
                    $"Game accepted actual size {clientW}×{clientH} (requested {reqW}×{reqH}).")
                : null);
        StatusChanged?.Invoke(this, CurrentStatus);
    }

    void Publish(MiniModeState state, string? reasonCode, string? message)
    {
        CurrentStatus = MakeStatus(state, reasonCode, message);
        StatusChanged?.Invoke(this, CurrentStatus);
    }

    MiniModeStatus MakeStatus(MiniModeState state, string? reasonCode, string? message)
    {
        var (reqW, reqH) = MiniModePlacement.ResolveTargetClientSize(Config);
        return new MiniModeStatus(
            State: state,
            IsActive: false,
            TargetHwnd: 0,
            TargetPid: 0,
            RequestedWidth: reqW,
            RequestedHeight: reqH,
            ActualOuterWidth: 0,
            ActualOuterHeight: 0,
            ActualClientWidth: 0,
            ActualClientHeight: 0,
            AlwaysOnTop: Config.AlwaysOnTop,
            SizeMismatchWarning: false,
            ReasonCode: reasonCode,
            Message: message);
    }

    void StartWatchdog(SavedWindowSnapshot snapshot)
    {
        CancelWatchdog();
        try
        {
            string? exe = Environment.ProcessPath;
            if (string.IsNullOrWhiteSpace(exe) || !File.Exists(exe)) return;
            var psi = new ProcessStartInfo(exe, WatchdogArgument)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                StandardInputEncoding = new UTF8Encoding(encoderShouldEmitUTF8Identifier: false)
            };
            var child = Process.Start(psi);
            if (child == null) return;
            child.StandardInput.WriteLine(JsonSerializer.Serialize(new WatchdogCommand("arm", snapshot)));
            child.StandardInput.Flush();
            _watchdog = child;
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Mini Mode watchdog start skipped: {ex.Message}");
        }
    }

    void CancelWatchdog()
    {
        var child = _watchdog;
        _watchdog = null;
        if (child == null) return;
        try
        {
            if (!child.HasExited)
            {
                child.StandardInput.WriteLine(JsonSerializer.Serialize(new WatchdogCommand("cancel")));
                child.StandardInput.Flush();
                child.StandardInput.Close();
                if (!child.WaitForExit(800))
                    child.Kill();
            }
        }
        catch { }
        finally { child.Dispose(); }
    }

    public static int RunWatchdog()
    {
        if (!Console.IsInputRedirected) return 2;
        string? armLine = Console.ReadLine()?.TrimStart('\uFEFF');
        if (string.IsNullOrWhiteSpace(armLine)) return 2;

        WatchdogCommand? armCmd;
        try { armCmd = JsonSerializer.Deserialize<WatchdogCommand>(armLine); }
        catch { return 2; }
        if (armCmd?.Snapshot == null || !string.Equals(armCmd.Action, "arm", StringComparison.OrdinalIgnoreCase))
            return 2;

        // Wait until parent sends "cancel" OR crashes (EOF -> null).
        while (true)
        {
            string? next = Console.ReadLine();
            if (next == null)
            {
                // Parent died unexpectedly — restore original game window safely.
                RestoreSnapshot(armCmd.Snapshot);
                return 0;
            }
            try
            {
                var cmd = JsonSerializer.Deserialize<WatchdogCommand>(next);
                if (string.Equals(cmd?.Action, "cancel", StringComparison.OrdinalIgnoreCase))
                    return 0;
            }
            catch { }
        }
    }

    static bool RestoreSnapshot(SavedWindowSnapshot snap)
    {
        if (!VerifyWindowIdentity(snap)) return false;
        nint hwnd = (nint)snap.Hwnd;

        nint topmostTarget = snap.OriginalTopmost ? HwndTopMost : HwndNoTopMost;
        SetWindowPos(hwnd, topmostTarget, 0, 0, 0, 0, SwpNoMove | SwpNoSize | SwpNoActivate);

        var wp = new WINDOWPLACEMENT
        {
            length = Marshal.SizeOf<WINDOWPLACEMENT>(),
            flags = snap.Flags,
            showCmd = snap.ShowCmd == SwShowMinimized ? SwShowMinimized : SwShowNoActivate,
            ptMinPosition = new POINT { X = snap.MinX, Y = snap.MinY },
            ptMaxPosition = new POINT { X = snap.MaxX, Y = snap.MaxY },
            rcNormalPosition = new RECT
            {
                Left = snap.NormalLeft,
                Top = snap.NormalTop,
                Right = snap.NormalRight,
                Bottom = snap.NormalBottom
            }
        };
        SetWindowPlacement(hwnd, ref wp);

        if (snap.ShowCmd != SwShowMinimized)
        {
            int w = Math.Max(MiniModePlacement.MinWidth, snap.NormalRight - snap.NormalLeft);
            int h = Math.Max(MiniModePlacement.MinHeight, snap.NormalBottom - snap.NormalTop);
            SetWindowPos(hwnd, topmostTarget, snap.NormalLeft, snap.NormalTop, w, h, SwpNoActivate | SwpFrameChanged);
        }
        return true;
    }

    static bool VerifyWindowIdentity(SavedWindowSnapshot snap)
    {
        nint hwnd = (nint)snap.Hwnd;
        if (hwnd == 0 || !IsWindow(hwnd)) return false;
        GetWindowThreadProcessId(hwnd, out uint pid);
        if (pid != snap.Pid) return false;
        string? start = Native.TryGetProcessStartTimeUtc(pid);
        if (!string.Equals(start, snap.ProcessStartTimeUtc, StringComparison.Ordinal)) return false;
        if (!string.IsNullOrEmpty(snap.ClassName) &&
            !string.Equals(GetWindowClassName(hwnd), snap.ClassName, StringComparison.Ordinal))
            return false;
        return true;
    }

    static string GetWindowClassName(nint hwnd)
    {
        var sb = new StringBuilder(128);
        return GetClassName(hwnd, sb, sb.Capacity) > 0 ? sb.ToString() : string.Empty;
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        StopMoveSizeHook();
        _timer.Stop();
        if (_snapshot != null)
        {
            var snap = _snapshot;
            _snapshot = null;
            RestoreSnapshot(snap);
        }
        CancelWatchdog();
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct WINDOWPLACEMENT
    {
        public int length;
        public int flags;
        public int showCmd;
        public POINT ptMinPosition;
        public POINT ptMaxPosition;
        public RECT rcNormalPosition;
    }

    [DllImport("user32.dll")] static extern bool IsWindow(nint hWnd);
    [DllImport("user32.dll")] static extern bool IsIconic(nint hWnd);
    [DllImport("user32.dll")] static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] static extern int GetClassName(nint hWnd, StringBuilder lpClassName, int nMaxCount);
    [DllImport("user32.dll", SetLastError = true)] static extern bool GetWindowPlacement(nint hWnd, ref WINDOWPLACEMENT lpwndpl);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPlacement(nint hWnd, ref WINDOWPLACEMENT lpwndpl);
    [DllImport("user32.dll")] static extern bool ShowWindow(nint hWnd, int nCmdShow);
    [DllImport("user32.dll", SetLastError = true)] static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int X, int Y, int cx, int cy, uint uFlags);
    [DllImport("user32.dll", SetLastError = true)] static extern bool GetWindowRect(nint hWnd, out RECT lpRect);
    [DllImport("user32.dll", SetLastError = true)] static extern bool GetClientRect(nint hWnd, out RECT lpRect);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")] static extern nint GetWindowLongPtr(nint hWnd, int nIndex);
    [DllImport("user32.dll")] static extern nint SetWinEventHook(uint eventMin, uint eventMax, nint hmodWinEventProc, WinEventDelegate lpfnWinEventProc, uint idProcess, uint idThread, uint dwFlags);
    [DllImport("user32.dll")] static extern bool UnhookWinEvent(nint hWinEventHook);
}
