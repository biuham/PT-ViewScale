using System.Runtime.InteropServices;
using Forms = System.Windows.Forms;

namespace PTViewScale.MiniMode;

public enum MiniModeState { Ready, Active, Unavailable, Error }
public enum MiniModeSizePreset { Small, Medium, Large, Custom }

public sealed record MiniModeConfig(
    MiniModeSizePreset SizePreset = MiniModeSizePreset.Medium,
    int CustomWidth = 640,
    int CustomHeight = 360,
    bool AlwaysOnTop = true,
    int? SavedLeft = null,
    int? SavedTop = null);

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

public sealed record MiniModeWorkArea(int Left, int Top, int Width, int Height)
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
        var all = Forms.Screen.AllScreens
            .Select(s => new MiniModeWorkArea(s.WorkingArea.Left, s.WorkingArea.Top, s.WorkingArea.Width, s.WorkingArea.Height))
            .ToArray();

        if (all.Length == 0)
        {
            var fallback = new MiniModeWorkArea(0, 0, 1920, 1040);
            return ([fallback], fallback);
        }

        if (hwnd != 0)
        {
            var scr = Forms.Screen.FromHandle(hwnd);
            var wa = scr.WorkingArea;
            if (wa.Width > 0 && wa.Height > 0)
                return (all, new MiniModeWorkArea(wa.Left, wa.Top, wa.Width, wa.Height));
        }

        var primary = Forms.Screen.PrimaryScreen?.WorkingArea ?? Forms.Screen.AllScreens[0].WorkingArea;
        return (all, new MiniModeWorkArea(primary.Left, primary.Top, primary.Width, primary.Height));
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
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT { public int Left, Top, Right, Bottom; }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr(nint hWnd, int nIndex);

    [DllImport("user32.dll")]
    static extern uint GetDpiForWindow(nint hwnd);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool AdjustWindowRectExForDpi(ref RECT lpRect, uint dwStyle, bool bMenu, uint dwExStyle, uint dpi);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetWindowRect(nint hWnd, out RECT lpRect);

    [DllImport("user32.dll", SetLastError = true)]
    static extern bool GetClientRect(nint hWnd, out RECT lpRect);
}
