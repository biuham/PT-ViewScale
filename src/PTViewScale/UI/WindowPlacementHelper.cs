using System.IO;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Interop;
using Forms = System.Windows.Forms;

namespace PTViewScale.UI;

public static class WindowPlacementHelper
{
    private record Placement(double Left, double Top, double Width, double Height);
    private static string PathName => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PTViewScale", "window-placement.json");
    [DllImport("dwmapi.dll")] private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);
    [DllImport("shcore.dll")] private static extern int GetDpiForMonitor(IntPtr monitor, int type, out uint dpiX, out uint dpiY);
    [DllImport("user32.dll")] private static extern IntPtr MonitorFromPoint(System.Drawing.Point point, uint flags);

    public static void Restore(Window window)
    {
        Placement? saved = null;
        try { if (File.Exists(PathName)) saved = JsonSerializer.Deserialize<Placement>(File.ReadAllText(PathName)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        var screen = Forms.Screen.PrimaryScreen!;
        if (saved is not null && double.IsFinite(saved.Left) && double.IsFinite(saved.Top))
            foreach (var candidate in Forms.Screen.AllScreens)
            {
                var bounds = candidate.WorkingArea;
                double scale = 1;
                try { if (GetDpiForMonitor(MonitorFromPoint(new System.Drawing.Point(bounds.Left, bounds.Top), 2), 0, out uint dpi, out _) == 0 && dpi > 0) scale = dpi / 96d; } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
                if (saved.Left >= bounds.Left / scale && saved.Left < bounds.Right / scale && saved.Top >= bounds.Top / scale && saved.Top < bounds.Bottom / scale) { screen = candidate; break; }
            }
        var area = screen.WorkingArea;
        double sx = 1, sy = 1;
        try { if (GetDpiForMonitor(MonitorFromPoint(new System.Drawing.Point(area.Left, area.Top), 2), 0, out uint dx, out uint dy) == 0 && dx > 0 && dy > 0) { sx = dx / 96d; sy = dy / 96d; } } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
        double left = area.Left / sx, top = area.Top / sy, width = area.Width / sx, height = area.Height / sy;
        window.MinWidth = Math.Min(640, width);
        window.MinHeight = Math.Min(560, height);
        window.Width = Math.Clamp(saved is { Width: > 0 } && double.IsFinite(saved.Width) ? saved.Width : 880, window.MinWidth, width);
        window.Height = Math.Clamp(saved is { Height: > 0 } && double.IsFinite(saved.Height) ? saved.Height : 680, window.MinHeight, height);
        window.Left = Math.Clamp(saved is not null && double.IsFinite(saved.Left) ? saved.Left : left + (width - window.Width) / 2, left, left + width - window.Width);
        window.Top = Math.Clamp(saved is not null && double.IsFinite(saved.Top) ? saved.Top : top + (height - window.Height) / 2, top, top + height - window.Height);
        window.WindowStartupLocation = WindowStartupLocation.Manual;
    }

    public static void Save(Window window)
    {
        var b = window.WindowState == WindowState.Normal ? new Rect(window.Left, window.Top, window.Width, window.Height) : window.RestoreBounds;
        try { Directory.CreateDirectory(Path.GetDirectoryName(PathName)!); File.WriteAllText(PathName, JsonSerializer.Serialize(new Placement(b.Left, b.Top, b.Width, b.Height))); } catch (Exception e) when (e is IOException or UnauthorizedAccessException) { }
    }

    public static void ApplyDarkTitleBar(Window window)
    {
        try { var handle = new WindowInteropHelper(window).Handle; int dark = 1, rounded = 2; if (DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)) != 0) DwmSetWindowAttribute(handle, 19, ref dark, sizeof(int)); DwmSetWindowAttribute(handle, 33, ref rounded, sizeof(int)); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }
}
