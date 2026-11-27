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

    public static void Restore(Window window)
    {
        Placement? saved = null;
        try { if (File.Exists(PathName)) saved = JsonSerializer.Deserialize<Placement>(File.ReadAllText(PathName)); } catch (Exception e) when (e is IOException or UnauthorizedAccessException or JsonException) { }
        var screen = saved is not null && double.IsFinite(saved.Left) && double.IsFinite(saved.Top)
            ? Forms.Screen.FromPoint(new System.Drawing.Point((int)Math.Clamp(saved.Left, int.MinValue, int.MaxValue), (int)Math.Clamp(saved.Top, int.MinValue, int.MaxValue)))
            : Forms.Screen.PrimaryScreen!;
        // ponytail: screen selection approximates DIP coordinates; use per-monitor DPI APIs for mixed-DPI precision.
        var scale = System.Windows.Media.VisualTreeHelper.GetDpi(window);
        var area = screen.WorkingArea;
        double left = area.Left / scale.DpiScaleX, top = area.Top / scale.DpiScaleY, width = area.Width / scale.DpiScaleX, height = area.Height / scale.DpiScaleY;
        window.Width = Math.Min(width, saved is { Width: > 0 } && double.IsFinite(saved.Width) ? saved.Width : 880);
        window.Height = Math.Min(height, saved is { Height: > 0 } && double.IsFinite(saved.Height) ? saved.Height : 680);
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
        try { var handle = new WindowInteropHelper(window).Handle; int dark = 1, rounded = 2; DwmSetWindowAttribute(handle, 20, ref dark, sizeof(int)); DwmSetWindowAttribute(handle, 33, ref rounded, sizeof(int)); } catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException) { }
    }
}
