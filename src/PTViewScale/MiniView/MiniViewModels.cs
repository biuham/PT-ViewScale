using System.Windows;
using PTViewScale.UI;
using Forms = System.Windows.Forms;

namespace PTViewScale.MiniView;

public enum MiniViewState { Disabled, Ready, Live, Paused, Unavailable, Error }
public enum MiniViewSizePreset { Small, Medium, Large }
public enum MiniViewOpacity { Percent50 = 50, Percent75 = 75, Percent100 = 100 }

public sealed record MiniViewConfig(
    MiniViewSizePreset SizePreset = MiniViewSizePreset.Medium,
    bool AlwaysOnTop = true,
    bool ClickThrough = false,
    MiniViewOpacity Opacity = MiniViewOpacity.Percent100,
    // Origins are virtual-desktop pixels; custom dimensions are DIPs including the header.
    double? SavedLeft = null,
    double? SavedTop = null,
    double? CustomWidth = null,
    double? CustomHeight = null);

public sealed record MiniViewStatus(
    MiniViewState State, bool IsOpen, nint TargetHwnd, uint TargetPid, string? ReasonCode, string? Message,
    bool ClickThrough, bool AlwaysOnTop, MiniViewSizePreset SizePreset, MiniViewOpacity Opacity);

public static class MiniViewPlacement
{
    internal const double HeaderHeight = 32;
    internal const double Aspect = 16d / 9;
    private const double EdgeMargin = 16;

    public static Size GetPresetSize(MiniViewSizePreset preset) => preset switch
    {
        MiniViewSizePreset.Small => new Size(320, 180),
        MiniViewSizePreset.Large => new Size(640, 360),
        _ => new Size(480, 270)
    };

    internal static Size GetWindowSize(MiniViewConfig config)
    {
        var width = config.CustomWidth is double w && double.IsFinite(w) && w > 0 ? w
            : config.CustomHeight is double h && double.IsFinite(h) && h > HeaderHeight ? (h - HeaderHeight) * Aspect
            : GetPresetSize(config.SizePreset).Width;
        width = Math.Max(GetPresetSize(MiniViewSizePreset.Small).Width, width);
        return new Size(width, HeaderHeight + width / Aspect);
    }

    // Keep virtual desktop origins in one coordinate space. Per-monitor scale applies only
    // to dimensions; scaling absolute origins per monitor can make adjacent displays overlap.
    internal static Int32Rect PlaceOnDesktop(Size size, Point? savedPixels, nint target)
    {
        var primary = Forms.Screen.PrimaryScreen;
        var preferred = target == 0 ? primary : Forms.Screen.FromHandle(target);
        var screens = Forms.Screen.AllScreens;
        var areas = screens.Select(screen =>
        {
            var area = screen.WorkingArea;
            var dip = WindowPlacementHelper.GetWorkingAreaDip(screen);
            return (new Rect(area.X, area.Y, area.Width, area.Height), area.Width / Math.Max(1, dip.Width));
        }).ToArray();
        return Place(size, savedPixels, areas,
            Math.Max(0, Array.IndexOf(screens, primary)), Math.Max(0, Array.IndexOf(screens, preferred)));
    }

    private static Int32Rect Place(Size size, Point? saved, (Rect Area, double Scale)[] monitors, int primary, int preferred)
    {
        var monitor = monitors[saved.HasValue ? primary : preferred];
        double mostOverlap = 0;
        if (saved is Point point)
        {
            foreach (var candidate in monitors)
            {
                var bounds = new Rect(point, Fit(candidate));
                bounds.Intersect(candidate.Area);
                double overlap = bounds.IsEmpty ? 0 : bounds.Width * bounds.Height;
                if (overlap <= mostOverlap) continue;
                mostOverlap = overlap;
                monitor = candidate;
            }
        }

        var (area, scale) = monitor;
        var fitted = Fit(monitor);
        double maxLeft = area.Right - fitted.Width;
        double maxTop = area.Bottom - fitted.Height;
        var origin = mostOverlap > 0 && saved is Point visible ? visible
            : new Point(maxLeft - EdgeMargin * scale, maxTop - EdgeMargin * scale);
        return new Int32Rect(
            (int)Math.Round(Math.Clamp(origin.X, area.Left, maxLeft)),
            (int)Math.Round(Math.Clamp(origin.Y, area.Top, maxTop)),
            (int)fitted.Width, (int)fitted.Height);

        Size Fit((Rect Area, double Scale) screen)
        {
            double header = HeaderHeight * screen.Scale;
            double width = Math.Min(Math.Min(size.Width * screen.Scale, screen.Area.Width),
                Math.Max(1, (screen.Area.Height - header) * Aspect));
            return new Size(Math.Round(width), Math.Min(screen.Area.Height, Math.Round(header + width / Aspect)));
        }
    }

    public static Int32Rect FitDestination(Int32Rect host, int sourceWidth, int sourceHeight)
    {
        if (host.Width <= 0 || host.Height <= 0 || sourceWidth <= 0 || sourceHeight <= 0) return Int32Rect.Empty;
        double scale = Math.Min((double)host.Width / sourceWidth, (double)host.Height / sourceHeight);
        int width = Math.Clamp((int)Math.Round(sourceWidth * scale), 1, host.Width);
        int height = Math.Clamp((int)Math.Round(sourceHeight * scale), 1, host.Height);
        return new Int32Rect(host.X + (host.Width - width) / 2, host.Y + (host.Height - height) / 2, width, height);
    }

    public static void RunSelfCheck()
    {
        Check(GetPresetSize(MiniViewSizePreset.Small) == new Size(320, 180), "small preset");
        Check(GetPresetSize(MiniViewSizePreset.Medium) == new Size(480, 270), "medium preset");
        Check(GetPresetSize(MiniViewSizePreset.Large) == new Size(640, 360), "large preset");

        var monitors = new[] { (new Rect(0, 0, 1920, 1040), 1d), (new Rect(-1600, -200, 1600, 900), 1.25) };
        var size = new Size(480, 302);
        Check(Place(size, new Point(-1650, -230), monitors, 0, 1) == new Int32Rect(-1600, -200, 600, 378), "negative monitor clamp");
        Check(Place(size, new Point(-5000, -5000), monitors, 0, 1) == new Int32Rect(1424, 722, 480, 302), "disconnected monitor fallback");

        var host = new Int32Rect(0, 32, 480, 270);
        Check(FitDestination(host, 16, 9) == host, "16:9 fit");
        Check(FitDestination(host, 21, 9) == new Int32Rect(0, 64, 480, 206), "21:9 fit");
        Check(FitDestination(host, 32, 9) == new Int32Rect(0, 99, 480, 135), "32:9 fit");

        static void Check(bool condition, string scenario)
        {
            if (!condition) throw new InvalidOperationException($"Mini View placement assertion failed: {scenario}.");
        }
    }
}
