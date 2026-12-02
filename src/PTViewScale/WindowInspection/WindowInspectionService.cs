using System.ComponentModel;
using System.Diagnostics;
using System.Runtime.InteropServices;
using PTViewScale.MonitorPicker;

namespace PTViewScale.WindowInspection;

internal sealed class WindowInspectionService : IWindowInspectionService
{
    const uint DwmwaCloaked = 14;
    const uint MonitorDefaultToNearest = 2;
    const int GwlStyle = -16;
    const int GwlExStyle = -20;
    const int SmXVirtualScreen = 76;
    const int SmYVirtualScreen = 77;
    const int SmCxVirtualScreen = 78;
    const int SmCyVirtualScreen = 79;

    const long WsCaption = 0x00C00000L;
    const long WsSysMenu = 0x00080000L;
    const long WsThickFrame = 0x00040000L;
    const long WsPopup = 0x80000000L;
    const long WsExTopmost = 0x00000008L;

    const uint QueryLimitedInformation = 0x1000;
    const uint TokenQuery = 0x0008;
    const int TokenElevationClass = 20;
    const int MonitorEdgeTolerancePx = 2;
    const int ClipTolerancePx = 2;

    [DllImport("user32.dll")]
    static extern bool IsIconic(nint hwnd);

    [DllImport("user32.dll")]
    static extern bool IsZoomed(nint hwnd);

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern int GetWindowTextW(nint hwnd, [Out] char[] text, int maxCount);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetClipCursor(out Native.Rect rect);

    [DllImport("dwmapi.dll")]
    static extern int DwmGetWindowAttribute(nint hwnd, uint attribute, out int value, int size);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool OpenProcessToken(nint process, uint access, out nint token);

    [DllImport("advapi32.dll", SetLastError = true)]
    static extern bool GetTokenInformation(nint token, int type, out int elevation, int length, out int returned);

    public IReadOnlyList<CandidateWindow> ListSelectableWindows() =>
        CustomWindowScanner.ListCandidateWindows();

    public ScreenRect GetVirtualDesktopBounds()
    {
        int left = Native.GetSystemMetrics(SmXVirtualScreen);
        int top = Native.GetSystemMetrics(SmYVirtualScreen);
        int width = Native.GetSystemMetrics(SmCxVirtualScreen);
        int height = Native.GetSystemMetrics(SmCyVirtualScreen);
        return new ScreenRect(left, top, left + width, top + height);
    }

    public ScreenRect? TryGetCurrentClipCursor() =>
        GetClipCursor(out var rect) ? ToScreenRect(rect) : null;

    public bool VerifyTargetIdentity(
        nint hwnd,
        uint expectedPid,
        string? expectedStartTimeUtc,
        string? expectedClassName)
    {
        if (hwnd == 0 || !Native.IsWindow(hwnd)) return false;
        if (Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid != expectedPid) return false;

        if (!string.IsNullOrEmpty(expectedStartTimeUtc))
        {
            string? actualStart = Native.TryGetProcessStartTimeUtc(pid);
            if (!string.Equals(actualStart, expectedStartTimeUtc, StringComparison.Ordinal))
                return false;
        }

        if (!string.IsNullOrEmpty(expectedClassName))
        {
            string? actualClass = TryGetWindowClassName(hwnd);
            if (!string.Equals(actualClass, expectedClassName, StringComparison.Ordinal))
                return false;
        }

        return true;
    }

    public WindowSnapshot CaptureSnapshot(
        nint hwnd,
        DetectedGameKind? gameKindHint = null,
        CursorSnapshotInfo? cursorOverride = null)
    {
        var timestamp = DateTimeOffset.UtcNow;
        var available = new List<string>();
        var unknown = new List<string>();
        var virtualDesktop = GetVirtualDesktopBounds();
        var cursor = cursorOverride ?? BuildCursorSnapshot(virtualDesktop, available, unknown);

        if (hwnd == 0 || !Native.IsWindow(hwnd))
        {
            return CreateInvalidSnapshot(
                timestamp,
                hwnd,
                gameKindHint ?? DetectedGameKind.Unknown,
                cursor,
                available,
                unknown,
                hwnd == 0 ? "TargetNotFound" : "InvalidWindow");
        }

        if (Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid == 0)
        {
            unknown.Add("ProcessId");
            return CreateInvalidSnapshot(
                timestamp,
                hwnd,
                gameKindHint ?? DetectedGameKind.Unknown,
                cursor,
                available,
                unknown,
                "ProcessLookupFailed");
        }
        available.Add("ProcessId");

        string processName = TryGetProcessName(pid, available, unknown);
        string windowTitle = TryGetWindowTitle(hwnd, available, unknown);
        string windowClass = TryGetWindowClassName(hwnd) ?? string.Empty;
        if (string.IsNullOrEmpty(windowClass)) unknown.Add("WindowClass");
        else available.Add("WindowClass");

        string? startTimeUtc = Native.TryGetProcessStartTimeUtc(pid);
        if (startTimeUtc == null) unknown.Add("ProcessStartTimeUtc");
        else available.Add("ProcessStartTimeUtc");

        bool? isElevated = TryIsProcessElevated(pid);
        if (isElevated == null) unknown.Add("IsElevated");
        else available.Add("IsElevated");

        var detectedGame = DetectGameKind(gameKindHint, processName, windowClass);
        var identity = new WindowIdentityInfo(
            hwnd,
            pid,
            processName,
            windowTitle,
            windowClass,
            startTimeUtc,
            true,
            detectedGame,
            isElevated);

        var geometry = CaptureGeometry(hwnd, available, unknown);
        var monitor = CaptureMonitor(hwnd, available, unknown);
        var state = CaptureState(hwnd, geometry, monitor, available, unknown);

        return new WindowSnapshot(
            timestamp,
            identity,
            geometry,
            state,
            monitor,
            cursor,
            available,
            unknown,
            null);
    }

    static WindowSnapshot CreateInvalidSnapshot(
        DateTimeOffset timestamp,
        nint hwnd,
        DetectedGameKind detectedGame,
        CursorSnapshotInfo cursor,
        List<string> available,
        List<string> unknown,
        string errorCode)
    {
        return new WindowSnapshot(
            timestamp,
            new WindowIdentityInfo(hwnd, 0, string.Empty, string.Empty, string.Empty, null, false, detectedGame, null),
            new WindowGeometryInfo(default, null, default, 0, 0, null, null),
            new WindowStateInfo(false, false, false, false, false, false, false, false, null, WindowModeKind.Unknown, false),
            new MonitorSnapshotInfo(null, null, null, default, default, null, null, null, null, null, null),
            cursor,
            available,
            unknown,
            errorCode);
    }

    WindowGeometryInfo CaptureGeometry(nint hwnd, List<string> available, List<string> unknown)
    {
        ScreenRect outer = default;
        if (Native.GetWindowRect(hwnd, out var outerRaw))
        {
            outer = ToScreenRect(outerRaw);
            available.Add("OuterBounds");
        }
        else
        {
            unknown.Add("OuterBounds");
        }

        ScreenRect? visibleFrame = null;
        if (Native.TryGetExtendedFrameBounds(hwnd) is { } ef)
        {
            visibleFrame = ToScreenRect(ef);
            available.Add("VisibleFrameBounds");
        }
        else
        {
            unknown.Add("VisibleFrameBounds");
        }

        ScreenRect clientScreen = default;
        int clientWidth = 0;
        int clientHeight = 0;
        if (Native.GetClientRect(hwnd, out var clientRaw))
        {
            clientWidth = Math.Max(0, clientRaw.Right - clientRaw.Left);
            clientHeight = Math.Max(0, clientRaw.Bottom - clientRaw.Top);
            try
            {
                clientScreen = ToScreenRect(Native.GetClientScreenRect(hwnd, clientRaw));
                available.Add("ClientScreenBounds");
            }
            catch (InvalidOperationException)
            {
                unknown.Add("ClientScreenBounds");
            }
        }
        else
        {
            unknown.Add("ClientScreenBounds");
        }

        double? clientAspect = clientWidth > 0 && clientHeight > 0 ? (double)clientWidth / clientHeight : null;
        double? windowAspect = outer.Width > 0 && outer.Height > 0 ? (double)outer.Width / outer.Height : null;

        return new WindowGeometryInfo(outer, visibleFrame, clientScreen, clientWidth, clientHeight, clientAspect, windowAspect);
    }

    static WindowStateInfo CaptureState(
        nint hwnd,
        WindowGeometryInfo geometry,
        MonitorSnapshotInfo monitor,
        List<string> available,
        List<string> unknown)
    {
        bool isVisible = Native.IsWindowVisible(hwnd);
        bool isMinimized = IsIconic(hwnd);
        bool isMaximized = IsZoomed(hwnd);
        bool isForeground = GetForegroundWindow() == hwnd;

        long? style = TryGetWindowLong(hwnd, GwlStyle);
        long? exStyle = TryGetWindowLong(hwnd, GwlExStyle);
        if (style == null) unknown.Add("WindowStyle");
        else available.Add("WindowStyle");
        if (exStyle == null) unknown.Add("WindowExStyle");
        else available.Add("WindowExStyle");

        bool isTopmost = exStyle is long ex && (ex & WsExTopmost) != 0;
        bool hasCaption = style is long s && (s & WsCaption) == WsCaption;
        bool hasSystemMenu = style is long s2 && (s2 & WsSysMenu) != 0;
        bool hasResizeBorder = style is long s3 && (s3 & WsThickFrame) != 0;
        bool isPopup = style is long s4 && (s4 & WsPopup) != 0;

        bool? isCloaked = DwmGetWindowAttribute(hwnd, DwmwaCloaked, out int cloakedVal, sizeof(int)) == 0
            ? cloakedVal != 0
            : null;
        if (isCloaked == null) unknown.Add("IsCloaked");
        else available.Add("IsCloaked");

        var (mode, isFullscreenUnknown) = ClassifyWindowMode(
            isMinimized,
            isMaximized,
            style != null,
            hasCaption,
            hasResizeBorder,
            isPopup,
            geometry,
            monitor);

        return new WindowStateInfo(
            isVisible,
            isMinimized,
            isMaximized,
            isForeground,
            isTopmost,
            hasCaption,
            hasSystemMenu,
            hasResizeBorder,
            isCloaked,
            mode,
            isFullscreenUnknown);
    }

    static (WindowModeKind Mode, bool IsFullscreenUnknown) ClassifyWindowMode(
        bool isMinimized,
        bool isMaximized,
        bool hasStyle,
        bool hasCaption,
        bool hasResizeBorder,
        bool isPopup,
        WindowGeometryInfo geometry,
        MonitorSnapshotInfo monitor)
    {
        if (isMinimized) return (WindowModeKind.Minimized, false);
        if (isMaximized) return (WindowModeKind.Maximized, false);
        if (!hasStyle) return (WindowModeKind.Unknown, false);

        if (monitor.MonitorBounds.IsValid && geometry.OuterBounds.IsValid &&
            CoversBounds(geometry.OuterBounds, monitor.MonitorBounds, MonitorEdgeTolerancePx))
        {
            if (!hasCaption && !hasResizeBorder && isPopup)
                return (WindowModeKind.BorderlessFullscreenInferred, false);

            return (WindowModeKind.FullscreenLikeUnknown, true);
        }

        if (!hasCaption) return (WindowModeKind.BorderlessWindow, false);
        return (WindowModeKind.Windowed, false);
    }

    static bool CoversBounds(ScreenRect inner, ScreenRect target, int tolerance) =>
        inner.Left <= target.Left + tolerance &&
        inner.Top <= target.Top + tolerance &&
        inner.Right >= target.Right - tolerance &&
        inner.Bottom >= target.Bottom - tolerance;

    MonitorSnapshotInfo CaptureMonitor(nint hwnd, List<string> available, List<string> unknown)
    {
        nint hMonitor = Native.MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        if (hMonitor == 0)
        {
            unknown.AddRange(["MonitorBounds", "WorkingArea", "DeviceName", "Dpi", "ScalingPercent"]);
            return new MonitorSnapshotInfo(null, null, null, default, default, null, null, null, null, null, null);
        }

        var info = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
        ScreenRect monitorBounds = default;
        ScreenRect workingArea = default;
        string? deviceName = null;
        bool? isPrimary = null;

        if (Native.GetMonitorInfo(hMonitor, ref info))
        {
            monitorBounds = ToScreenRect(info.monitor);
            workingArea = ToScreenRect(info.work);
            deviceName = string.IsNullOrWhiteSpace(info.device) ? null : info.device.TrimEnd('\0');
            isPrimary = (info.flags & 1) != 0;
            available.Add("MonitorBounds");
            available.Add("WorkingArea");
        }
        else
        {
            unknown.Add("MonitorBounds");
            unknown.Add("WorkingArea");
        }

        string? stableKey = null;
        string? displayName = null;
        int? resWidth = null;
        int? resHeight = null;
        int? refreshHz = null;

        if (!string.IsNullOrEmpty(deviceName))
        {
            available.Add("DeviceName");
            var scan = DisplayModeSession.ScanAllDisplays();
            var matched = scan.Ok
                ? Array.Find(scan.Monitors, m => string.Equals(m.DeviceName, deviceName, StringComparison.OrdinalIgnoreCase))
                : null;
            if (matched != null)
            {
                stableKey = MonitorIdentity.BuildStableKey(matched);
                displayName = string.IsNullOrWhiteSpace(matched.FriendlyName) ? matched.DeviceName : matched.FriendlyName;
                if (matched.CurrentWidth > 0 && matched.CurrentHeight > 0)
                {
                    resWidth = matched.CurrentWidth;
                    resHeight = matched.CurrentHeight;
                }
                if (matched.CurrentHz > 1) refreshHz = matched.CurrentHz;
            }
            else
            {
                var mode = Native.DevMode.Create();
                if (Native.EnumDisplaySettings(deviceName, -1, ref mode))
                {
                    if (mode.dmPelsWidth > 0 && mode.dmPelsHeight > 0)
                    {
                        resWidth = (int)mode.dmPelsWidth;
                        resHeight = (int)mode.dmPelsHeight;
                    }
                    if (mode.dmDisplayFrequency > 1)
                        refreshHz = (int)mode.dmDisplayFrequency;
                }
            }
        }
        else
        {
            unknown.Add("DeviceName");
        }

        if (resWidth == null || resHeight == null) unknown.Add("Resolution");
        else available.Add("Resolution");
        if (refreshHz == null) unknown.Add("RefreshRateHz");
        else available.Add("RefreshRateHz");

        uint? dpi = null;
        int? scalingPercent = null;
        uint rawDpi = Native.GetDpiForWindow(hwnd);
        if (rawDpi > 0)
        {
            dpi = rawDpi;
            scalingPercent = (int)Math.Round(rawDpi * 100.0 / 96.0);
            available.Add("Dpi");
            available.Add("ScalingPercent");
        }
        else
        {
            unknown.Add("Dpi");
            unknown.Add("ScalingPercent");
        }

        return new MonitorSnapshotInfo(
            stableKey,
            deviceName,
            displayName,
            monitorBounds,
            workingArea,
            resWidth,
            resHeight,
            refreshHz,
            isPrimary,
            dpi,
            scalingPercent);
    }

    CursorSnapshotInfo BuildCursorSnapshot(ScreenRect virtualDesktop, List<string> available, List<string> unknown)
    {
        var clip = TryGetCurrentClipCursor();
        if (clip == null) unknown.Add("CurrentClipRect");
        else available.Add("CurrentClipRect");

        bool confined = clip is { IsValid: true } c && virtualDesktop.IsValid &&
            (c.Left > virtualDesktop.Left + ClipTolerancePx ||
             c.Top > virtualDesktop.Top + ClipTolerancePx ||
             c.Right < virtualDesktop.Right - ClipTolerancePx ||
             c.Bottom < virtualDesktop.Bottom - ClipTolerancePx);

        string ownership = clip == null
            ? "unknown"
            : confined ? "external_or_system_clip" : "none";

        return new CursorSnapshotInfo(
            clip,
            virtualDesktop.IsValid ? virtualDesktop : null,
            confined,
            "Free",
            null,
            ownership);
    }

    static DetectedGameKind DetectGameKind(DetectedGameKind? hint, string processName, string windowClass)
    {
        if (hint is { } h && h != DetectedGameKind.Unknown) return h;

        if (string.Equals(processName, "PlayTogether", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(windowClass, "UnityWndClass", StringComparison.Ordinal))
            return DetectedGameKind.PlayTogether;

        if (processName.Contains("VALORANT", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(processName, "RiotClientServices", StringComparison.OrdinalIgnoreCase))
            return DetectedGameKind.Valorant;

        return DetectedGameKind.Unknown;
    }

    static string TryGetProcessName(uint pid, List<string> available, List<string> unknown)
    {
        try
        {
            using var proc = Process.GetProcessById(checked((int)pid));
            available.Add("ProcessName");
            return proc.ProcessName;
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            unknown.Add("ProcessName");
            return "Unknown";
        }
    }

    static string TryGetWindowTitle(nint hwnd, List<string> available, List<string> unknown)
    {
        var buf = new char[512];
        Marshal.SetLastPInvokeError(0);
        int len = GetWindowTextW(hwnd, buf, buf.Length);
        if (len > 0)
        {
            available.Add("WindowTitle");
            return new string(buf, 0, len);
        }

        if (Marshal.GetLastPInvokeError() != 0)
            unknown.Add("WindowTitle");
        else
            available.Add("WindowTitle");
        return string.Empty;
    }

    static string? TryGetWindowClassName(nint hwnd)
    {
        var buf = new char[256];
        int len = Native.GetClassNameW(hwnd, buf, buf.Length);
        return len > 0 ? new string(buf, 0, len) : null;
    }

    static long? TryGetWindowLong(nint hwnd, int index)
    {
        try { return Native.WindowLong(hwnd, index); }
        catch (Win32Exception) { return null; }
    }

    static bool? TryIsProcessElevated(uint pid)
    {
        nint process = Native.OpenProcess(QueryLimitedInformation, false, pid);
        if (process == 0) return null;
        try
        {
            if (!OpenProcessToken(process, TokenQuery, out nint token)) return null;
            try
            {
                return GetTokenInformation(token, TokenElevationClass, out int elevated, sizeof(int), out _)
                    ? elevated != 0
                    : null;
            }
            finally
            {
                Native.CloseHandle(token);
            }
        }
        finally
        {
            Native.CloseHandle(process);
        }
    }

    static ScreenRect ToScreenRect(Native.Rect r) => new(r.Left, r.Top, r.Right, r.Bottom);
}
