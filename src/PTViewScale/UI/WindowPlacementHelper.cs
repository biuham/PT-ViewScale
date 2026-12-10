using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace PTViewScale.UI;

public static class WindowPlacementHelper
{
    internal const int CurrentLayoutVersion = 4;
    internal const double PreferredWidth = 1440;
    internal const double PreferredHeight = 924;
    internal const double UpgradeMinWidth = 1360;
    internal const double UpgradeMinHeight = 924;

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

        var workDip = FindWorkAreaForSavedPlacement(saved) ?? GetWorkingAreaDip(Forms.Screen.PrimaryScreen!);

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
        double workW = workDip.Width;
        double workH = workDip.Height;

        bool hasValidSize = saved is { Width: > 0, Height: > 0 }
                            && double.IsFinite(saved.Width)
                            && double.IsFinite(saved.Height);
        bool restoreUserSize = hasValidSize && saved!.LayoutVersion >= CurrentLayoutVersion;
        double minW = Math.Min(restoreUserSize ? Math.Clamp(saved!.Width, 640, 1000) : 1000, workW);
        double minH = Math.Min(restoreUserSize ? Math.Clamp(saved!.Height, 560, 680) : 680, workH);

        double maxStartupW = Math.Max(minW, workW * 0.94);
        double maxStartupH = Math.Max(minH, workH * 0.94);

        double adaptiveDefaultW = Math.Clamp(PreferredWidth, minW, maxStartupW);
        double adaptiveDefaultH = Math.Clamp(PreferredHeight, minH, maxStartupH);

        double width;
        double height;

        if (!hasValidSize)
        {
            width = adaptiveDefaultW;
            height = adaptiveDefaultH;
        }
        else if (!restoreUserSize)
        {
            // Upgrade older saved bounds to fit the precision layout if working area allows,
            // while preserving any larger user-chosen size.
            double upgradeFloorW = Math.Clamp(UpgradeMinWidth, minW, maxStartupW);
            double upgradeFloorH = Math.Clamp(UpgradeMinHeight, minH, maxStartupH);
            width = Math.Clamp(Math.Max(saved!.Width, upgradeFloorW), minW, workW);
            height = Math.Clamp(Math.Max(saved.Height, upgradeFloorH), minH, workH);
        }
        else
        {
            // Respect explicit user resize from current layout version, clamped to current monitor.
            width = Math.Clamp(saved!.Width, minW, workW);
            height = Math.Clamp(saved.Height, minH, workH);
        }

        bool hasValidPos = saved is not null
                           && double.IsFinite(saved.Left)
                           && double.IsFinite(saved.Top);

        double left;
        double top;
        if (hasValidPos && IsReasonablyOnWorkArea(workDip, saved!.Left, saved.Top, width, height))
        {
            left = Math.Clamp(saved.Left, workDip.Left, workDip.Left + (workW - width));
            top = !restoreUserSize && saved.Top + height > workDip.Bottom
                ? workDip.Top + (workH - height) / 2
                : Math.Clamp(saved.Top, workDip.Top, workDip.Top + (workH - height));
        }
        else
        {
            left = workDip.Left + (workW - width) / 2;
            top = workDip.Top + (workH - height) / 2;
        }

        return (minW, minH, width, height, left, top);
    }

    private static bool IsReasonablyOnWorkArea(Rect workDip, double left, double top, double width, double height)
    {
        double right = left + width;
        double bottom = top + height;
        double overlapX = Math.Min(right, workDip.Right) - Math.Max(left, workDip.Left);
        double overlapY = Math.Min(bottom, workDip.Bottom) - Math.Max(top, workDip.Top);
        return overlapX >= Math.Min(160, width * 0.4) && overlapY >= Math.Min(120, height * 0.4);
    }

    private static Rect? FindWorkAreaForSavedPlacement(Placement? saved)
    {
        if (saved is null || !double.IsFinite(saved.Left) || !double.IsFinite(saved.Top))
            return null;

        double probeX = saved.Left + (double.IsFinite(saved.Width) && saved.Width > 0 ? saved.Width / 2 : 0);
        double probeY = saved.Top + (double.IsFinite(saved.Height) && saved.Height > 0 ? saved.Height / 2 : 0);

        Rect? primaryWorkArea = null;
        foreach (var candidate in Forms.Screen.AllScreens)
        {
            var rect = GetWorkingAreaDip(candidate);
            if (probeX >= rect.Left && probeX < rect.Right && probeY >= rect.Top && probeY < rect.Bottom)
                return rect;
            if (candidate.Primary)
                primaryWorkArea = rect;
        }
        return primaryWorkArea;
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
