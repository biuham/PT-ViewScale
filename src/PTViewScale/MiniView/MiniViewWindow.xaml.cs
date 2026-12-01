using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PTViewScale.MiniView;

public partial class MiniViewWindow : Window
{
    private const int ExtendedStyle = -20;
    private const int NoActivate = 0x08000000;
    private const int Transparent = 0x20;
    private const uint PositionFlags = 0x0014; // SWP_NOACTIVATE | SWP_NOZORDER
    private static readonly Brush LiveBrush = new SolidColorBrush(Color.FromRgb(94, 234, 212));
    private nint _handle;
    private bool _clickThrough;
    private bool _trackingBounds;

    public MiniViewWindow() => InitializeComponent();

    public event EventHandler? ReturnToGameRequested;
    public event EventHandler? CloseRequested;
    public event EventHandler? PinToggled;
    public event EventHandler? BoundsChanged;

    internal void ApplyPlacement(MiniViewConfig config, nint target)
    {
        Point? saved = config.SavedLeft is double left && double.IsFinite(left)
            && config.SavedTop is double top && double.IsFinite(top) ? new Point(left, top) : null;
        var bounds = MiniViewPlacement.PlaceOnDesktop(MiniViewPlacement.GetWindowSize(config), saved, target);
        if (_handle == 0)
        {
            var size = MiniViewPlacement.GetPresetSize(config.SizePreset);
            Width = size.Width;
            Height = size.Height + MiniViewPlacement.HeaderHeight;
            new WindowInteropHelper(this).EnsureHandle();
        }

        SetWindowPos(_handle, 0, bounds.X, bounds.Y, bounds.Width, bounds.Height, PositionFlags);
    }

    public void ApplyPreset(MiniViewSizePreset preset)
    {
        var bounds = GetDesktopBounds();
        ApplyPlacement(new MiniViewConfig(preset, SavedLeft: bounds?.X, SavedTop: bounds?.Y), 0);
    }

    internal Int32Rect? GetDesktopBounds() => GetWindowRect(_handle, out var rect)
        ? new Int32Rect(rect.Left, rect.Top, rect.Right - rect.Left, rect.Bottom - rect.Top) : null;

    internal Int32Rect GetPreviewBounds()
    {
        if (!Preview.IsArrangeValid || Preview.ActualWidth <= 0 || Preview.ActualHeight <= 0
            || !GetClientRect(_handle, out var client)) return Int32Rect.Empty;
        var origin = new NativePoint();
        if (!ClientToScreen(_handle, ref origin)) return Int32Rect.Empty;
        var start = Preview.PointToScreen(new Point());
        var end = Preview.PointToScreen(new Point(Preview.ActualWidth, Preview.ActualHeight));
        int left = Math.Clamp((int)Math.Round(start.X) - origin.X, 0, client.Right);
        int top = Math.Clamp((int)Math.Round(start.Y) - origin.Y, 0, client.Bottom);
        int right = Math.Clamp((int)Math.Round(end.X) - origin.X, left, client.Right);
        int bottom = Math.Clamp((int)Math.Round(end.Y) - origin.Y, top, client.Bottom);
        return new Int32Rect(left, top, right - left, bottom - top);
    }

    public void SetClickThrough(bool enabled)
    {
        _clickThrough = enabled;
        if (_handle == 0) return;
        int style = GetWindowLong(_handle, ExtendedStyle) | NoActivate;
        SetWindowLong(_handle, ExtendedStyle, enabled ? style | Transparent : style & ~Transparent);
    }

    public void SetOpacity(MiniViewOpacity opacity)
    {
        // Fade only the WPF chrome; the session fades the thumbnail independently.
        // Avoid WPF per-pixel layering on the DWM destination HWND.
        Header.Opacity = (double)opacity / 100;
    }

    internal void SetAlwaysOnTop(bool enabled)
    {
        Topmost = enabled;
        PinButton.Content = enabled ? "Pinned" : "Pin";
        PinButton.ToolTip = enabled ? "Disable always on top" : "Enable always on top";
    }

    internal void ShowStatus(MiniViewStatus status)
    {
        StatusBadge.Text = status.State.ToString();
        StatusDot.Fill = status.State == MiniViewState.Live ? LiveBrush : StatusBadge.Foreground;
        StatusMessage.Text = status.Message ?? string.Empty;
        StatusMessage.Visibility = status.State == MiniViewState.Live ? Visibility.Collapsed : Visibility.Visible;
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        _handle = new WindowInteropHelper(this).Handle;
        HwndSource.FromHwnd(_handle)?.AddHook(WindowMessage);
        SetClickThrough(_clickThrough);
    }

    protected override void OnClosed(EventArgs e)
    {
        HwndSource.FromHwnd(_handle)?.RemoveHook(WindowMessage);
        _handle = 0;
        base.OnClosed(e);
    }

    internal void StartTrackingBounds() => _trackingBounds = true;

    private nint WindowMessage(nint hwnd, int message, nint wParam, nint lParam, ref bool handled)
    {
        switch (message)
        {
            case 0x0021: // WM_MOUSEACTIVATE
                handled = true;
                return 3; // MA_NOACTIVATE: deliver the click without activating Mini View.
            case 0x0084 when _clickThrough: // WM_NCHITTEST
                handled = true;
                return -1; // HTTRANSPARENT
            case 0x0214: // WM_SIZING
                LockAspect((int)wParam, lParam);
                handled = true;
                return 1;
            case 0x0232 when _trackingBounds: // WM_EXITSIZEMOVE
                Dispatcher.BeginInvoke(DispatcherPriority.Background, new Action(ClampDraggedBounds));
                break;
        }
        return 0;
    }

    private void LockAspect(int edge, nint address)
    {
        var rect = Marshal.PtrToStructure<NativeRect>(address);
        var dpi = VisualTreeHelper.GetDpi(this);
        int header = (int)Math.Round(MiniViewPlacement.HeaderHeight * dpi.DpiScaleY);
        int minWidth = (int)Math.Ceiling(MinWidth * dpi.DpiScaleX);
        int proposedWidth = edge is 3 or 6
            ? (int)Math.Round((rect.Bottom - rect.Top - header) * MiniViewPlacement.Aspect)
            : rect.Right - rect.Left;
        int width = Math.Max(minWidth, proposedWidth);
        int height = header + (int)Math.Round(width / MiniViewPlacement.Aspect);

        if (edge is 1 or 4 or 7) rect.Left = rect.Right - width;
        else rect.Right = rect.Left + width;
        if (edge is 3 or 4 or 5) rect.Top = rect.Bottom - height;
        else rect.Bottom = rect.Top + height;
        Marshal.StructureToPtr(rect, address, false);
    }

    private void ClampDraggedBounds()
    {
        if (GetDesktopBounds() is not Int32Rect bounds) return;
        double scale = VisualTreeHelper.GetDpi(this).DpiScaleX;
        var place = MiniViewPlacement.PlaceOnDesktop(new Size(bounds.Width / scale, bounds.Height / scale),
            new Point(bounds.X, bounds.Y), 0);
        if (place != bounds) SetWindowPos(_handle, 0, place.X, place.Y, place.Width, place.Height, PositionFlags);
        BoundsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void HeaderMouseDown(object sender, MouseButtonEventArgs e) => DragMove();
    private void TogglePin(object sender, RoutedEventArgs e) => PinToggled?.Invoke(this, EventArgs.Empty);
    private void RequestReturn(object sender, RoutedEventArgs e) => ReturnToGameRequested?.Invoke(this, EventArgs.Empty);
    private void RequestClose(object sender, RoutedEventArgs e) => CloseRequested?.Invoke(this, EventArgs.Empty);

    [StructLayout(LayoutKind.Sequential)]
    internal struct NativeRect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativePoint { public int X, Y; }

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")] private static extern int GetWindowLong(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")] private static extern int SetWindowLong(nint hwnd, int index, int value);
    [DllImport("user32.dll")] private static extern bool SetWindowPos(nint hwnd, nint insertAfter, int x, int y, int width, int height, uint flags);
    [DllImport("user32.dll")] private static extern bool GetWindowRect(nint hwnd, out NativeRect rect);
    [DllImport("user32.dll")] internal static extern bool GetClientRect(nint hwnd, out NativeRect rect);
    [DllImport("user32.dll")] private static extern bool ClientToScreen(nint hwnd, ref NativePoint point);
}
