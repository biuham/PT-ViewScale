using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace PTViewScale.MiniMode;

public enum MiniModeState { Ready, Active, Unavailable, Error }
public enum MiniModeSizePreset { Small, Medium, Large, Custom }
public enum MiniModeSnapPosition { TopLeft, TopRight, BottomLeft, BottomRight, Center, LastPosition }

public sealed record MiniModeConfig(
    MiniModeSizePreset SizePreset = MiniModeSizePreset.Medium,
    int CustomWidth = 640,
    int CustomHeight = 360,
    bool AlwaysOnTop = true,
    int? SavedLeft = null,
    int? SavedTop = null,
    MiniModeSnapPosition SnapPosition = MiniModeSnapPosition.BottomRight,
    bool MagneticSnap = true,
    string? SavedMonitorId = null);

public sealed record MiniModeStatus(
    MiniModeState State,
    bool IsActive,
    nint TargetHwnd,
    uint TargetPid,
    int RequestedWidth,
    int RequestedHeight,
    int ActualOuterWidth,
    int ActualOuterHeight,
    int ActualClientWidth,
    int ActualClientHeight,
    bool AlwaysOnTop,
    bool SizeMismatchWarning,
    string? ReasonCode,
    string? Message);

public sealed record MiniModeWorkArea(int Left, int Top, int Width, int Height, string? MonitorId = null, uint Dpi = 96)
{
    public int Right => Left + Width;
    public int Bottom => Top + Height;
}

public static class MiniModePlacement
{
    public const int MinWidth = 320;
    public const int MinHeight = 180;
    public const int MaxWidth = 3840;
    public const int MaxHeight = 2160;
    public const int DefaultMarginPx = 16;
    public const int EdgeMarginDip = 12;
    public const int MagneticSnapThresholdDip = 24;

    public static int DipToPx(int dip, uint dpi) =>
        (int)Math.Round(dip * (dpi > 0 ? dpi : 96u) / 96.0, MidpointRounding.AwayFromZero);

    public static (int Width, int Height) ResolveTargetClientSize(MiniModeConfig config) => config.SizePreset switch
    {
        MiniModeSizePreset.Small => (480, 270),
        MiniModeSizePreset.Medium => (640, 360),
        MiniModeSizePreset.Large => (960, 540),
        MiniModeSizePreset.Custom => (
            Math.Clamp(config.CustomWidth, MinWidth, MaxWidth),
            Math.Clamp(config.CustomHeight, MinHeight, MaxHeight)),
        _ => (640, 360)
    };

    public static string? ValidateCustomSize(int width, int height)
    {
        if (width < MinWidth || height < MinHeight)
            return Localization.T($"Kích thước tối thiểu là {MinWidth} × {MinHeight}.", $"Minimum size is {MinWidth} × {MinHeight}.");
        if (width > MaxWidth || height > MaxHeight)
            return Localization.T($"Kích thước tối đa là {MaxWidth} × {MaxHeight}.", $"Maximum size is {MaxWidth} × {MaxHeight}.");
        return null;
    }

    public static (int X, int Y, int Width, int Height) ComputePlacement(
        int outerWidth,
        int outerHeight,
        int? savedLeft,
        int? savedTop,
        IReadOnlyList<MiniModeWorkArea> workAreas,
        MiniModeWorkArea preferredWorkArea)
    {
        var area = preferredWorkArea;
        if (savedLeft is int sl && savedTop is int st && workAreas.Count > 0)
        {
            var matched = FindOverlappingWorkArea(sl, st, outerWidth, outerHeight, workAreas);
            if (matched != null)
            {
                area = matched;
                int w = Math.Min(outerWidth, Math.Max(MinWidth, area.Width));
                int h = Math.Min(outerHeight, Math.Max(MinHeight, area.Height));
                int cx = Math.Clamp(sl, area.Left, Math.Max(area.Left, area.Right - w));
                int cy = Math.Clamp(st, area.Top, Math.Max(area.Top, area.Bottom - h));
                return (cx, cy, w, h);
            }
        }

        int finalW = Math.Min(outerWidth, Math.Max(MinWidth, area.Width));
        int finalH = Math.Min(outerHeight, Math.Max(MinHeight, area.Height));
        int defaultX = Math.Max(area.Left, area.Right - finalW - DefaultMarginPx);
        int defaultY = Math.Max(area.Top, area.Bottom - finalH - DefaultMarginPx);
        return (defaultX, defaultY, finalW, finalH);
    }

    public static (int X, int Y, int Width, int Height) ComputeSmartPlacement(
        int outerWidth,
        int outerHeight,
        MiniModeSnapPosition snapPosition,
        int? savedLeft,
        int? savedTop,
        string? savedMonitorId,
        IReadOnlyList<MiniModeWorkArea> workAreas,
        MiniModeWorkArea preferredWorkArea)
    {
        var area = preferredWorkArea;
        if (snapPosition == MiniModeSnapPosition.LastPosition)
        {
            if (savedLeft is int sl && savedTop is int st && workAreas.Count > 0)
            {
                MiniModeWorkArea? matched = null;
                if (!string.IsNullOrWhiteSpace(savedMonitorId))
                {
                    matched = workAreas.FirstOrDefault(a =>
                        string.Equals(a.MonitorId, savedMonitorId, StringComparison.OrdinalIgnoreCase));
                }
                matched ??= FindOverlappingWorkArea(sl, st, outerWidth, outerHeight, workAreas);
                if (matched != null)
                {
                    area = matched;
                    int lw = Math.Min(outerWidth, Math.Max(MinWidth, area.Width));
                    int lh = Math.Min(outerHeight, Math.Max(MinHeight, area.Height));
                    int cx = Math.Clamp(sl, area.Left, Math.Max(area.Left, area.Right - lw));
                    int cy = Math.Clamp(st, area.Top, Math.Max(area.Top, area.Bottom - lh));
                    return (cx, cy, lw, lh);
                }
            }
            // Fallback when no valid saved position/monitor exists.
            snapPosition = MiniModeSnapPosition.BottomRight;
        }

        int w = Math.Min(outerWidth, Math.Max(MinWidth, area.Width));
        int h = Math.Min(outerHeight, Math.Max(MinHeight, area.Height));
        int margin = DipToPx(EdgeMarginDip, area.Dpi);
        int maxX = Math.Max(area.Left, area.Right - w);
        int maxY = Math.Max(area.Top, area.Bottom - h);

        int x, y;
        switch (snapPosition)
        {
            case MiniModeSnapPosition.TopLeft:
                x = area.Left + margin;
                y = area.Top + margin;
                break;
            case MiniModeSnapPosition.TopRight:
                x = area.Right - w - margin;
                y = area.Top + margin;
                break;
            case MiniModeSnapPosition.BottomLeft:
                x = area.Left + margin;
                y = area.Bottom - h - margin;
                break;
            case MiniModeSnapPosition.Center:
                x = area.Left + (area.Width - w) / 2;
                y = area.Top + (area.Height - h) / 2;
                break;
            case MiniModeSnapPosition.BottomRight:
            default:
                x = area.Right - w - margin;
                y = area.Bottom - h - margin;
                break;
        }

        return (Math.Clamp(x, area.Left, maxX), Math.Clamp(y, area.Top, maxY), w, h);
    }

    public static (int X, int Y)? ComputeMagneticSnap(
        int left,
        int top,
        int width,
        int height,
        MiniModeWorkArea area)
    {
        int margin = DipToPx(EdgeMarginDip, area.Dpi);
        int threshold = DipToPx(MagneticSnapThresholdDip, area.Dpi);
        int maxX = Math.Max(area.Left, area.Right - width);
        int maxY = Math.Max(area.Top, area.Bottom - height);

        int targetLeft = Math.Clamp(area.Left + margin, area.Left, maxX);
        int targetRight = Math.Clamp(area.Right - width - margin, area.Left, maxX);
        int targetTop = Math.Clamp(area.Top + margin, area.Top, maxY);
        int targetBottom = Math.Clamp(area.Bottom - height - margin, area.Top, maxY);

        int snappedX = left;
        int snappedY = top;
        bool changed = false;

        int distLeft = Math.Abs(left - targetLeft);
        int distRight = Math.Abs(left - targetRight);
        if (left < targetLeft || distLeft <= threshold)
        {
            if (distLeft <= distRight || left < targetLeft)
            {
                snappedX = targetLeft;
                changed |= snappedX != left;
            }
            else if (distRight <= threshold)
            {
                snappedX = targetRight;
                changed |= snappedX != left;
            }
        }
        else if (left > targetRight || distRight <= threshold)
        {
            snappedX = targetRight;
            changed |= snappedX != left;
        }

        int distTop = Math.Abs(top - targetTop);
        int distBottom = Math.Abs(top - targetBottom);
        if (top < targetTop || distTop <= threshold)
        {
            if (distTop <= distBottom || top < targetTop)
            {
                snappedY = targetTop;
                changed |= snappedY != top;
            }
            else if (distBottom <= threshold)
            {
                snappedY = targetBottom;
                changed |= snappedY != top;
            }
        }
        else if (top > targetBottom || distBottom <= threshold)
        {
            snappedY = targetBottom;
            changed |= snappedY != top;
        }

        return changed ? (snappedX, snappedY) : null;
    }

    public static MiniModeWorkArea? FindOverlappingWorkArea(int x, int y, int width, int height, IReadOnlyList<MiniModeWorkArea> areas)
    {
        MiniModeWorkArea? best = null;
        long bestOverlap = 0;
        int right = x + width;
        int bottom = y + height;

        foreach (var a in areas)
        {
            int ow = Math.Min(right, a.Right) - Math.Max(x, a.Left);
            int oh = Math.Min(bottom, a.Bottom) - Math.Max(y, a.Top);
            if (ow > 0 && oh > 0)
            {
                long overlap = (long)ow * oh;
                if (overlap > bestOverlap)
                {
                    bestOverlap = overlap;
                    best = a;
                }
            }
        }

        if (best != null) return best;

        // Also match if the saved rect is just past the edge of a monitor (e.g. dragged near taskbar/border).
        foreach (var a in areas)
        {
            if (right > a.Left - 128 && x < a.Right + 128 && bottom > a.Top - 256 && y < a.Bottom + 256)
                return a;
        }
        return null;
    }

    public static (IReadOnlyList<MiniModeWorkArea> All, MiniModeWorkArea Preferred) GetWorkAreas(nint hwnd)
    {
        var all = new List<MiniModeWorkArea>();
        foreach (var s in Forms.Screen.AllScreens)
        {
            var pt = new POINT
            {
                X = s.Bounds.Left + Math.Max(1, s.Bounds.Width / 2),
                Y = s.Bounds.Top + Math.Max(1, s.Bounds.Height / 2)
            };
            nint hmon = MonitorFromPoint(pt, MonitorDefaultToNearest);
            if (hmon != 0 && TryGetMonitorWorkArea(hmon, out var win32Area))
            {
                all.Add(win32Area);
            }
            else
            {
                all.Add(new MiniModeWorkArea(
                    s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Width, s.WorkingArea.Height,
                    s.DeviceName, 96));
            }
        }

        if (all.Count == 0)
        {
            var fallback = new MiniModeWorkArea(0, 0, 1920, 1040, null, 96);
            return ([fallback], fallback);
        }

        if (hwnd != 0)
        {
            nint hmon = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
            if (hmon != 0 && TryGetMonitorWorkArea(hmon, out var win32Preferred))
                return (all, win32Preferred);
        }

        nint primaryMon = MonitorFromPoint(new POINT { X = 0, Y = 0 }, MonitorDefaultToPrimary);
        if (primaryMon != 0 && TryGetMonitorWorkArea(primaryMon, out var primaryArea))
            return (all, primaryArea);

        return (all, all[0]);
    }

    public static bool TryGetWorkAreaForWindow(nint hwnd, out MiniModeWorkArea area)
    {
        area = default!;
        if (hwnd == 0) return false;
        nint hmon = MonitorFromWindow(hwnd, MonitorDefaultToNearest);
        return hmon != 0 && TryGetMonitorWorkArea(hmon, out area);
    }

    static bool TryGetMonitorWorkArea(nint hmon, out MiniModeWorkArea area)
    {
        area = default!;
        var mi = new MONITORINFOEXW { cbSize = Marshal.SizeOf<MONITORINFOEXW>() };
        if (!GetMonitorInfoW(hmon, ref mi))
            return false;

        int w = mi.rcWork.Right - mi.rcWork.Left;
        int h = mi.rcWork.Bottom - mi.rcWork.Top;
        if (w <= 0 || h <= 0) return false;

        uint dpi = 96;
        try
        {
            if (GetDpiForMonitor(hmon, 0, out uint dpiX, out _) == 0 && dpiX >= 96 && dpiX <= 480)
                dpi = dpiX;
        }
        catch { }

        string? deviceId = string.IsNullOrWhiteSpace(mi.szDevice) ? null : mi.szDevice.Trim();
        area = new MiniModeWorkArea(mi.rcWork.Left, mi.rcWork.Top, w, h, deviceId, dpi);
        return true;
    }

    public static (int OuterW, int OuterH) ComputeOuterSizeForClient(nint hwnd, int clientW, int clientH)
    {
        uint style = (uint)GetWindowLongPtr(hwnd, -16);
        uint exStyle = (uint)GetWindowLongPtr(hwnd, -20);
        uint dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) dpi = 96;

        var rect = new RECT { Left = 0, Top = 0, Right = clientW, Bottom = clientH };
        if (AdjustWindowRectExForDpi(ref rect, style, false, exStyle, dpi))
        {
            int w = rect.Right - rect.Left;
            int h = rect.Bottom - rect.Top;
            if (w >= clientW && h >= clientH && w <= clientW + 120 && h <= clientH + 120)
                return (w, h);
        }

        if (GetWindowRect(hwnd, out var wr) && GetClientRect(hwnd, out var cr))
        {
            int frameW = Math.Clamp((wr.Right - wr.Left) - (cr.Right - cr.Left), 0, 80);
            int frameH = Math.Clamp((wr.Bottom - wr.Top) - (cr.Bottom - cr.Top), 0, 100);
            return (clientW + frameW, clientH + frameH);
        }

        return (clientW, clientH);
    }

    public static void RunSelfCheck()
    {
        static void Assert(bool cond, string msg)
        {
            if (!cond) throw new InvalidOperationException($"MiniModePlacement self-check failed: {msg}");
        }

        Assert(ResolveTargetClientSize(new(MiniModeSizePreset.Small)) == (480, 270), "Small preset should be 480x270.");
        Assert(ResolveTargetClientSize(new(MiniModeSizePreset.Medium)) == (640, 360), "Medium preset should be 640x360.");
        Assert(ResolveTargetClientSize(new(MiniModeSizePreset.Large)) == (960, 540), "Large preset should be 960x540.");
        Assert(ResolveTargetClientSize(new(MiniModeSizePreset.Custom, 100, 100)) == (MinWidth, MinHeight), "Custom min clamp failed.");

        var primary = new MiniModeWorkArea(0, 0, 1920, 1040);
        var leftNeg = new MiniModeWorkArea(-1920, 0, 1920, 1040);

        // Default bottom-right above taskbar
        var def = ComputePlacement(640, 360, null, null, [primary, leftNeg], primary);
        Assert(def.X == 1920 - 640 - DefaultMarginPx && def.Y == 1040 - 360 - DefaultMarginPx, "Default bottom-right placement mismatch.");

        // Negative-coordinate monitor clamping
        var neg = ComputePlacement(640, 360, -1950, 1200, [primary, leftNeg], primary);
        Assert(neg.X == -1920 && neg.Y == 1040 - 360, "Negative-coordinate clamping failed.");

        // Disconnected monitor fallback to preferred work area
        var disc = ComputePlacement(640, 360, 4200, 200, [primary], primary);
        Assert(disc.X == 1920 - 640 - DefaultMarginPx && disc.Y == 1040 - 360 - DefaultMarginPx, "Disconnected monitor fallback failed.");

        // Smart Snap 6 modes + DPI scaling (144 DPI = 1.5x -> 12 DIP = 18px, 24 DIP = 36px)
        var hiDpi = new MiniModeWorkArea(0, 0, 1920, 1040, @"\\.\DISPLAY1", 144);
        var negMon = new MiniModeWorkArea(-1920, 0, 1920, 1040, @"\\.\DISPLAY2", 96);
        Assert(DipToPx(EdgeMarginDip, 144) == 18 && DipToPx(MagneticSnapThresholdDip, 144) == 36, "DPI scaling mismatch.");

        var tl = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.TopLeft, null, null, null, [hiDpi], hiDpi);
        Assert(tl.X == 18 && tl.Y == 18, "TopLeft smart snap failed.");
        var tr = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.TopRight, null, null, null, [hiDpi], hiDpi);
        Assert(tr.X == 1920 - 640 - 18 && tr.Y == 18, "TopRight smart snap failed.");
        var bl = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.BottomLeft, null, null, null, [hiDpi], hiDpi);
        Assert(bl.X == 18 && bl.Y == 1040 - 360 - 18, "BottomLeft smart snap failed.");
        var br = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.BottomRight, null, null, null, [hiDpi], hiDpi);
        Assert(br.X == 1920 - 640 - 18 && br.Y == 1040 - 360 - 18, "BottomRight smart snap failed.");
        var ctr = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.Center, null, null, null, [hiDpi], hiDpi);
        Assert(ctr.X == (1920 - 640) / 2 && ctr.Y == (1040 - 360) / 2, "Center smart snap failed.");
        var lastNeg = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.LastPosition, -1500, 120, @"\\.\DISPLAY2", [hiDpi, negMon], hiDpi);
        Assert(lastNeg.X == -1500 && lastNeg.Y == 120, "LastPosition on negative monitor failed.");
        var lastGone = ComputeSmartPlacement(640, 360, MiniModeSnapPosition.LastPosition, -1500, 120, @"\\.\DISPLAY9", [hiDpi], hiDpi);
        Assert(lastGone.X == 1920 - 640 - 18 && lastGone.Y == 1040 - 360 - 18, "LastPosition disconnected fallback failed.");

        // Magnetic Snap within 24 DIP threshold vs outside threshold
        var magIn = ComputeMagneticSnap(30, 32, 640, 360, hiDpi);
        Assert(magIn == (18, 18), "Magnetic snap inside threshold failed.");
        var magOut = ComputeMagneticSnap(400, 300, 640, 360, hiDpi);
        Assert(magOut == null, "Magnetic snap outside threshold should return null.");
    }

    const uint MonitorDefaultToPrimary = 1;
    const uint MonitorDefaultToNearest = 2;

    [StructLayout(LayoutKind.Sequential)]
    struct POINT { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct MONITORINFOEXW
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)]
        public string szDevice;
    }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll")]
    static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    static extern nint MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool GetMonitorInfoW(nint hMonitor, ref MONITORINFOEXW lpmi);

    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool AdjustWindowRectExForDpi(ref RECT lpRect, uint dwStyle, bool bMenu, uint dwExStyle, uint dpi);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetClientRect(nint hWnd, out RECT lpRect);
}
