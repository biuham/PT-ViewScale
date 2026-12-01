using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace PTViewScale.UI;

public static class WindowPlacementHelper
{
    internal const int CurrentLayoutVersion = 2; // v2: Play Together Frame Hold full-view layout
    internal const double PreferredWidth = 1160;
    internal const double PreferredHeight = 840;
    internal const double UpgradeMinWidth = 1080;
    internal const double UpgradeMinHeight = 830;
    internal const double SafeMarginDip = 24;

    internal record Placement(double Left, double Top, double Width, double Height, int LayoutVersion = 0);

    private static string PathName => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PTViewScale",
        "window-placement.json");

    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(System.Drawing.Point point, uint flags);

    public static void Restore(Window window)
    {
        Placement? saved = null;
        try
        {
            if (File.Exists(PathName))
                saved = JsonSerializer.Deserialize<Placement>(File.ReadAllText(PathName));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }

        var screen = FindMonitorForSavedPlacement(saved) ?? Forms.Screen.PrimaryScreen!;
        var workDip = GetWorkingAreaDip(screen);

        var (minW, minH, targetW, targetH, targetL, targetT) = ComputeStartupBounds(workDip, saved);

        window.MinWidth = minW;
        window.MinHeight = minH;
        window.Width = targetW;
        window.Height = targetH;
        window.Left = targetL;
        window.Top = targetT;
        window.WindowStartupLocation = WindowStartupLocation.Manual;
    }

    internal static (double MinWidth, double MinHeight, double Width, double Height, double Left, double Top) ComputeStartupBounds(
        Rect workDip,
        Placement? saved)
    {
        double workW = Math.Max(320, workDip.Width);
        double workH = Math.Max(320, workDip.Height);

        double minW = Math.Min(640, workW);
        double minH = Math.Min(560, workH);

        double maxStartupW = Math.Max(minW, workW - SafeMarginDip);
        double maxStartupH = Math.Max(minH, workH - SafeMarginDip);

        double adaptiveDefaultW = Math.Clamp(PreferredWidth, minW, maxStartupW);
        double adaptiveDefaultH = Math.Clamp(PreferredHeight, minH, maxStartupH);

        bool hasValidSize = saved is { Width: > 0, Height: > 0 }
                            && double.IsFinite(saved.Width)
                            && double.IsFinite(saved.Height);

        double width;
        double height;

        if (!hasValidSize)
        {
            width = adaptiveDefaultW;
            height = adaptiveDefaultH;
        }
        else if (saved!.LayoutVersion < CurrentLayoutVersion)
        {
            // Upgrade pre-Frame-Hold saved bounds to fit the new layout if working area allows,
            // while preserving any larger user-chosen size.
            double upgradeFloorW = Math.Clamp(UpgradeMinWidth, minW, maxStartupW);
            double upgradeFloorH = Math.Clamp(UpgradeMinHeight, minH, maxStartupH);
            width = Math.Clamp(Math.Max(saved.Width, upgradeFloorW), minW, workW);
            height = Math.Clamp(Math.Max(saved.Height, upgradeFloorH), minH, workH);
        }
        else
        {
            // Respect explicit user resize from current layout version, clamped to current monitor.
            width = Math.Clamp(saved.Width, minW, workW);
            height = Math.Clamp(saved.Height, minH, workH);
        }

        bool hasValidPos = saved is not null
                           && double.IsFinite(saved.Left)
                           && double.IsFinite(saved.Top);

        double left;
        double top;
        if (hasValidPos && IsReasonablyOnWorkArea(workDip, saved!.Left, saved.Top, width, height))
        {
            left = Math.Clamp(saved.Left, workDip.Left, workDip.Left + workW - width);
            top = Math.Clamp(saved.Top, workDip.Top, workDip.Top + workH - height);
        }
        else
        {
            left = workDip.Left + (workW - width) / 2;
            top = workDip.Top + (workH - height) / 2;
        }

        return (minW, minH, Math.Round(width), Math.Round(height), Math.Round(left), Math.Round(top));
    }

    private static bool IsReasonablyOnWorkArea(Rect workDip, double left, double top, double width, double height)
    {
        double right = left + width;
        double bottom = top + height;
        double overlapX = Math.Min(right, workDip.Right) - Math.Max(left, workDip.Left);
        double overlapY = Math.Min(bottom, workDip.Bottom) - Math.Max(top, workDip.Top);
        return overlapX >= Math.Min(160, width * 0.4) && overlapY >= Math.Min(120, height * 0.4);
    }

    private static Forms.Screen? FindMonitorForSavedPlacement(Placement? saved)
    {
        if (saved is null || !double.IsFinite(saved.Left) || !double.IsFinite(saved.Top))
            return null;

        double probeX = saved.Left + (double.IsFinite(saved.Width) && saved.Width > 0 ? saved.Width / 2 : 0);
        double probeY = saved.Top + (double.IsFinite(saved.Height) && saved.Height > 0 ? saved.Height / 2 : 0);

        foreach (var candidate in Forms.Screen.AllScreens)
        {
            var rect = GetWorkingAreaDip(candidate);
            if (probeX >= rect.Left && probeX < rect.Right && probeY >= rect.Top && probeY < rect.Bottom)
                return candidate;
        }
        return null;
    }

    internal static Rect GetWorkingAreaDip(Forms.Screen screen)
    {
        var area = screen.WorkingArea;
        double sx = 1, sy = 1;
        try
        {
            var center = new System.Drawing.Point(area.Left + area.Width / 2, area.Top + area.Height / 2);
            if (GetDpiForMonitor(MonitorFromPoint(center, 2), 0, out uint dx, out uint dy) == 0 && dx > 0 && dy > 0)
            {
                sx = dx / 96d;
                sy = dy / 96d;
            }
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }

        return new Rect(area.Left / sx, area.Top / sy, area.Width / sx, area.Height / sy);
    }

    public static void Save(Window window)
    {
        var b = window.WindowState == WindowState.Normal
            ? new Rect(window.Left, window.Top, window.Width, window.Height)
            : window.RestoreBounds;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(PathName)!);
            File.WriteAllText(PathName, JsonSerializer.Serialize(new Placement(b.Left, b.Top, b.Width, b.Height, CurrentLayoutVersion)));
        }
        catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static void ApplyDarkTitleBar(Window window)
    {
        try
        {
            var handle = new WindowInteropHelper(window).Handle;
            int dark = 1, rounded = 2;
            if (DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0)
                DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int));
            DwmSetWindowAttribute(handle, 33, ref rounded, sizeof(int));
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }
}
