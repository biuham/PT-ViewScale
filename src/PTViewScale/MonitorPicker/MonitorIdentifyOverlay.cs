using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PTViewScale.MonitorPicker;

internal sealed class MonitorIdentifyOverlayManager : IDisposable
{
    const int GwlExStyle = -20;
    const long WsExTransparent = 0x00000020L;
    const long WsExToolWindow = 0x00000080L;
    const long WsExNoActivate = 0x08000000L;
    const uint MonitorDefaultToNearest = 2;
    const int MdtEffectiveDpi = 0;
    const uint SwpNoSize = 0x0001;
    const uint SwpNoZOrder = 0x0004;
    const uint SwpNoActivate = 0x0010;
    static readonly nint HwndTopMost = -1;

    static readonly TimeSpan DefaultDuration = TimeSpan.FromMilliseconds(2500);

    static readonly Brush SurfaceBrush = FreezeBrush(Color.FromArgb(0xEE, 0x15, 0x19, 0x1F));
    static readonly Brush BorderDefaultBrush = FreezeBrush(Color.FromRgb(0x29, 0x31, 0x3C));
    static readonly Brush BorderSelectedBrush = FreezeBrush(Color.FromRgb(0x75, 0x94, 0xB7));
    static readonly Brush AccentBrush = FreezeBrush(Color.FromRgb(0xA8, 0xC5, 0xE5));
    static readonly Brush AccentMutedBrush = FreezeBrush(Color.FromRgb(0x23, 0x33, 0x45));
    static readonly Brush PrimaryTextBrush = FreezeBrush(Color.FromRgb(0xF4, 0xF4, 0xF5));
    static readonly Brush SecondaryTextBrush = FreezeBrush(Color.FromRgb(0xA0, 0xAA, 0xBA));
    static readonly Brush SuccessBrush = FreezeBrush(Color.FromRgb(0x75, 0xC9, 0xA3));
    static readonly Brush SuccessMutedBrush = FreezeBrush(Color.FromRgb(0x1B, 0x2E, 0x26));
    static readonly Brush WarningBrush = FreezeBrush(Color.FromRgb(0xD6, 0xB3, 0x78));
    static readonly Brush WarningMutedBrush = FreezeBrush(Color.FromRgb(0x2E, 0x26, 0x18));
    static readonly FontFamily UiFont = new("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas");

    readonly List<Window> _activeWindows = [];
    DispatcherTimer? _timer;
    bool _disposed;

    public void ShowIdentify(IReadOnlyList<MonitorPickerItem> monitors, TimeSpan? duration = null)
    {
        if (_disposed)
            throw new ObjectDisposedException(nameof(MonitorIdentifyOverlayManager));

        CloseAll();

        if (monitors == null || monitors.Count == 0)
            return;

        var effectiveDuration = duration is { TotalMilliseconds: > 0 } d ? d : DefaultDuration;

        foreach (var monitor in monitors)
        {
            var overlay = CreateOverlayWindow(monitor);
            _activeWindows.Add(overlay);
            overlay.Show();
        }

        var dispatcher = Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
        _timer = new DispatcherTimer(DispatcherPriority.Normal, dispatcher)
        {
            Interval = effectiveDuration
        };
        _timer.Tick += OnTimerTick;
        _timer.Start();
    }

    public void CloseAll()
    {
        if (_timer != null)
        {
            _timer.Stop();
            _timer.Tick -= OnTimerTick;
            _timer = null;
        }

        if (_activeWindows.Count == 0)
            return;

        foreach (var win in _activeWindows)
        {
            try
            {
                win.Close();
            }
            catch (Exception)
            {
                // Window may already be closed.
            }
        }
        _activeWindows.Clear();
    }

    public void Dispose()
    {
        if (_disposed)
            return;
        _disposed = true;
        CloseAll();
    }

    void OnTimerTick(object? sender, EventArgs e) => CloseAll();

    static Window CreateOverlayWindow(MonitorPickerItem monitor)
    {
        var (workRect, dpiX, dpiY) = ResolveMonitorWorkArea(monitor);
        double scaleX = dpiX / 96.0;
        double scaleY = dpiY / 96.0;

        var win = new Window
        {
            WindowStyle = WindowStyle.None,
            AllowsTransparency = true,
            Background = Brushes.Transparent,
            ResizeMode = ResizeMode.NoResize,
            ShowInTaskbar = false,
            ShowActivated = false,
            Focusable = false,
            IsHitTestVisible = false,
            Topmost = true,
            SizeToContent = SizeToContent.WidthAndHeight,
            WindowStartupLocation = WindowStartupLocation.Manual,
            Left = (workRect.Left + (workRect.Right - workRect.Left) / 2.0) / scaleX,
            Top = (workRect.Top + (workRect.Bottom - workRect.Top) / 2.0) / scaleY,
            Content = BuildOverlayContent(monitor)
        };

        win.SourceInitialized += (_, _) =>
        {
            nint hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == 0) return;

            long exStyle = GetWindowLongPtrCompat(hwnd, GwlExStyle);
            exStyle |= WsExNoActivate | WsExToolWindow | WsExTransparent;
            SetWindowLongPtrCompat(hwnd, GwlExStyle, exStyle);

            // Move HWND onto the target monitor in physical pixels before layout completes
            // so PerMonitorV2 DPI scaling matches the target monitor even with negative coordinates.
            int probeX = workRect.Left + Math.Max(1, (workRect.Right - workRect.Left) / 2);
            int probeY = workRect.Top + Math.Max(1, (workRect.Bottom - workRect.Top) / 2);
            SetWindowPos(hwnd, HwndTopMost, probeX, probeY, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
        };

        win.Loaded += (_, _) =>
        {
            nint hwnd = new WindowInteropHelper(win).Handle;
            if (hwnd == 0) return;

            var dpi = VisualTreeHelper.GetDpi(win);
            int pxW = Math.Max(1, (int)Math.Round(win.ActualWidth * dpi.DpiScaleX));
            int pxH = Math.Max(1, (int)Math.Round(win.ActualHeight * dpi.DpiScaleY));

            int workW = Math.Max(1, workRect.Right - workRect.Left);
            int workH = Math.Max(1, workRect.Bottom - workRect.Top);
            int targetX = workRect.Left + (workW - pxW) / 2;
            int targetY = workRect.Top + (workH - pxH) / 2;

            SetWindowPos(hwnd, HwndTopMost, targetX, targetY, 0, 0, SwpNoSize | SwpNoActivate);
        };

        return win;
    }

    static UIElement BuildOverlayContent(MonitorPickerItem monitor)
    {
        var badge = new Border
        {
            Width = 56,
            Height = 56,
            CornerRadius = new CornerRadius(12),
            Background = AccentMutedBrush,
            BorderBrush = BorderSelectedBrush,
            BorderThickness = new Thickness(1),
            Margin = new Thickness(0, 0, 16, 0),
            VerticalAlignment = VerticalAlignment.Center,
            Child = new TextBlock
            {
                Text = monitor.DisplayNumber.ToString(),
                FontFamily = UiFont,
                FontSize = 28,
                FontWeight = FontWeights.Bold,
                Foreground = AccentBrush,
                HorizontalAlignment = HorizontalAlignment.Center,
                VerticalAlignment = VerticalAlignment.Center
            }
        };

        var infoStack = new StackPanel
        {
            VerticalAlignment = VerticalAlignment.Center
        };

        infoStack.Children.Add(new TextBlock
        {
            Text = monitor.DisplayName,
            FontFamily = UiFont,
            FontSize = 16,
            FontWeight = FontWeights.SemiBold,
            Foreground = PrimaryTextBrush
        });

        infoStack.Children.Add(new TextBlock
        {
            Text = $"{monitor.CurrentWidth}×{monitor.CurrentHeight} @ {monitor.CurrentHz} Hz",
            FontFamily = MonoFont,
            FontSize = 13,
            Foreground = SecondaryTextBrush,
            Margin = new Thickness(0, 3, 0, 0)
        });

        if (monitor.IsPrimary || monitor.IsSelected || monitor.ValorantDetected)
        {
            var tags = new WrapPanel { Margin = new Thickness(0, 8, 0, 0) };
            if (monitor.IsPrimary)
                tags.Children.Add(BuildTag("Primary", AccentMutedBrush, AccentBrush));
            if (monitor.IsSelected)
                tags.Children.Add(BuildTag("Selected", SuccessMutedBrush, SuccessBrush));
            if (monitor.ValorantDetected)
                tags.Children.Add(BuildTag("Valorant", WarningMutedBrush, WarningBrush));
            infoStack.Children.Add(tags);
        }

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(badge);
        row.Children.Add(infoStack);

        return new Border
        {
            Background = SurfaceBrush,
            BorderBrush = monitor.IsSelected ? BorderSelectedBrush : BorderDefaultBrush,
            BorderThickness = new Thickness(1.5),
            CornerRadius = new CornerRadius(14),
            Padding = new Thickness(20, 16, 22, 16),
            Child = row
        };
    }

    static Border BuildTag(string text, Brush background, Brush foreground) =>
        new()
        {
            Background = background,
            CornerRadius = new CornerRadius(6),
            Padding = new Thickness(8, 3, 8, 3),
            Margin = new Thickness(0, 0, 6, 0),
            Child = new TextBlock
            {
                Text = text,
                FontFamily = UiFont,
                FontSize = 11.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = foreground
            }
        };

    static (RECT WorkRect, uint DpiX, uint DpiY) ResolveMonitorWorkArea(MonitorPickerItem monitor)
    {
        var fallback = new RECT
        {
            Left = monitor.PositionX,
            Top = monitor.PositionY,
            Right = monitor.PositionX + Math.Max(1, monitor.CurrentWidth),
            Bottom = monitor.PositionY + Math.Max(1, monitor.CurrentHeight)
        };

        var center = new POINT
        {
            X = monitor.PositionX + Math.Max(1, monitor.CurrentWidth) / 2,
            Y = monitor.PositionY + Math.Max(1, monitor.CurrentHeight) / 2
        };

        nint hMonitor = MonitorFromPoint(center, MonitorDefaultToNearest);
        if (hMonitor == 0)
            return (fallback, 96, 96);

        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        var workRect = GetMonitorInfoW(hMonitor, ref info) ? info.rcWork : fallback;

        uint dpiX = 96, dpiY = 96;
        try
        {
            if (GetDpiForMonitor(hMonitor, MdtEffectiveDpi, out uint dx, out uint dy) == 0 && dx > 0 && dy > 0)
            {
                dpiX = dx;
                dpiY = dy;
            }
        }
        catch (Exception ex) when (ex is DllNotFoundException or EntryPointNotFoundException)
        {
            // Fall back to 96 DPI on older systems.
        }

        return (workRect, dpiX, dpiY);
    }

    static SolidColorBrush FreezeBrush(Color color)
    {
        var brush = new SolidColorBrush(color);
        brush.Freeze();
        return brush;
    }

    static long GetWindowLongPtrCompat(nint hwnd, int index) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, index).ToInt64() : GetWindowLong32(hwnd, index);

    static void SetWindowLongPtrCompat(nint hwnd, int index, long value)
    {
        if (IntPtr.Size == 8)
            SetWindowLongPtr64(hwnd, index, new nint(value));
        else
            SetWindowLong32(hwnd, index, unchecked((int)value));
    }

    [StructLayout(LayoutKind.Sequential)]
    struct POINT
    {
        public int X, Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct RECT
    {
        public int Left, Top, Right, Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    struct MONITORINFO
    {
        public uint cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    static extern nint MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfoW(nint hMonitor, ref MONITORINFO lpmi);

    [DllImport("shcore.dll")]
    static extern int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr64(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetWindowLong32(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW")]
    static extern nint SetWindowLongPtr64(nint hWnd, int nIndex, nint dwNewLong);

    [DllImport("user32.dll", EntryPoint = "SetWindowLongW")]
    static extern int SetWindowLong32(nint hWnd, int nIndex, int dwNewLong);
}
