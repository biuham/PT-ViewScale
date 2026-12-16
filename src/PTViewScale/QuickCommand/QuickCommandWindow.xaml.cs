using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;

namespace PTViewScale.QuickCommand;

public partial class QuickCommandWindow : Window
{
    private const uint MonitorDefaultToNearest = 2;
    private const int MdtEffectiveDpi = 0;
    private const uint SwpNoSize = 0x0001;
    private const uint SwpNoZOrder = 0x0004;
    private const uint SwpNoActivate = 0x0010;
    private static readonly nint HwndTopMost = -1;

    private static readonly Brush ActivePillBg = FreezeBrush(0x14, 0x2A, 0x27);
    private static readonly Brush ActivePillBorder = FreezeBrush(0x2A, 0x6B, 0x5E);
    private static readonly Brush ActivePillFg = FreezeBrush(0x65, 0xD4, 0xBC);
    private static readonly Brush InactivePillBg = FreezeBrush(0x17, 0x22, 0x30);
    private static readonly Brush InactivePillBorder = FreezeBrush(0x29, 0x34, 0x42);
    private static readonly Brush InactivePillFg = FreezeBrush(0xA8, 0xC5, 0xE5);

    private static QuickCommandWindow? _activeInstance;

    private readonly QuickCommandPaletteContext _context;
    private readonly RECT _targetWorkRect;
    private readonly uint _targetDpiX;
    private readonly uint _targetDpiY;
    private readonly List<QuickCommandRow> _rows = [];

    private nint _ownHwnd;
    private bool _isClosing;

    private sealed record QuickCommandRow(
        QuickCommandItem Item,
        string? ShortcutLabel,
        Visibility ShortcutVisibility,
        string Title,
        string Subtitle,
        Visibility SubtitleVisibility,
        string? BadgeText,
        Visibility BadgeVisibility,
        Brush PillBackground,
        Brush PillBorder,
        Brush PillForeground);

    [StructLayout(LayoutKind.Sequential)]
    private struct POINT
    {
        public int X;
        public int Y;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct RECT
    {
        public int Left;
        public int Top;
        public int Right;
        public int Bottom;
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct MONITORINFO
    {
        public int cbSize;
        public RECT rcMonitor;
        public RECT rcWork;
        public uint dwFlags;
    }

    [DllImport("user32.dll")]
    private static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll")]
    private static extern nint MonitorFromPoint(POINT pt, uint dwFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetCursorPos(out POINT lpPoint);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetMonitorInfoW(nint hMonitor, ref MONITORINFO lpmi);

    [DllImport("shcore.dll")]
    private static extern int GetDpiForMonitor(nint hmonitor, int dpiType, out uint dpiX, out uint dpiY);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetWindowPos(nint hWnd, nint hWndInsertAfter, int x, int y, int cx, int cy, uint uFlags);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindow(nint hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool IsIconic(nint hWnd);

    [DllImport("user32.dll")]
    private static extern nint GetForegroundWindow();

    [DllImport("user32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetForegroundWindow(nint hWnd);

    public QuickCommandWindow(QuickCommandPaletteContext context)
    {
        _context = context ?? throw new ArgumentNullException(nameof(context));

        InitializeComponent();

        (_targetWorkRect, _targetDpiX, _targetDpiY) = ResolveTargetMonitorWorkArea(_context.PreviousForegroundHwnd);
        double scaleX = _targetDpiX / 96.0;
        double scaleY = _targetDpiY / 96.0;
        double workW = Math.Max(1, _targetWorkRect.Right - _targetWorkRect.Left);
        double workH = Math.Max(1, _targetWorkRect.Bottom - _targetWorkRect.Top);
        Left = (_targetWorkRect.Left + Math.Max(0, (workW - Width * scaleX) / 2.0)) / scaleX;
        Top = (_targetWorkRect.Top + Math.Max(0, (workH - 360 * scaleY) / 2.0)) / scaleY;

        PlaceholderText.Text = string.IsNullOrWhiteSpace(_context.SearchPlaceholder)
            ? "Type a command..."
            : _context.SearchPlaceholder;
        EmptyStateLabel.Text = string.IsNullOrWhiteSpace(_context.EmptyStateText)
            ? "No matching commands."
            : _context.EmptyStateText;
        FooterHintLabel.Text = string.IsNullOrWhiteSpace(_context.FooterHintText)
            ? "↑↓ Navigate · Enter Run · 1-9 Quick · Esc Close"
            : _context.FooterHintText;

        ApplyFilter(string.Empty);

        SourceInitialized += OnSourceInitialized;
        Loaded += OnLoaded;
        Deactivated += OnDeactivated;
        Closed += OnClosed;
        PreviewKeyDown += OnWindowPreviewKeyDown;
    }

    public static void ShowPalette(QuickCommandPaletteContext context)
    {
        ArgumentNullException.ThrowIfNull(context);

        var dispatcher = Application.Current?.Dispatcher;
        if (dispatcher != null && !dispatcher.CheckAccess())
        {
            dispatcher.BeginInvoke(() => ShowPalette(context));
            return;
        }

        if (_activeInstance != null)
        {
            _activeInstance.CloseAndRestoreFocus();
            return;
        }

        var window = new QuickCommandWindow(context);
        _activeInstance = window;
        window.Show();
        window.Activate();
    }

    private void OnSourceInitialized(object? sender, EventArgs e)
    {
        _ownHwnd = new WindowInteropHelper(this).Handle;
        if (_ownHwnd == 0)
            return;

        int probeX = _targetWorkRect.Left + Math.Max(1, (_targetWorkRect.Right - _targetWorkRect.Left) / 2);
        int probeY = _targetWorkRect.Top + Math.Max(1, (_targetWorkRect.Bottom - _targetWorkRect.Top) / 2);
        SetWindowPos(_ownHwnd, HwndTopMost, probeX, probeY, 0, 0, SwpNoSize | SwpNoZOrder | SwpNoActivate);
    }

    private void OnLoaded(object sender, RoutedEventArgs e)
    {
        CenterOnTargetWorkArea();
        FocusSearchBox();
        Dispatcher.BeginInvoke(DispatcherPriority.Input, FocusSearchBox);
    }

    private void OnDeactivated(object? sender, EventArgs e)
    {
        if (_isClosing)
            return;

        _isClosing = true;
        Close();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        // A native WM_CLOSE can deactivate the window before Closed is raised.
        _isClosing = true;
        base.OnClosing(e);
        if (e.Cancel)
            _isClosing = false;
    }

    private void OnClosed(object? sender, EventArgs e)
    {
        _isClosing = true;
        if (ReferenceEquals(_activeInstance, this))
            _activeInstance = null;
    }

    private void FocusSearchBox()
    {
        if (_isClosing)
            return;

        Activate();
        SearchBox.Focus();
        Keyboard.Focus(SearchBox);
    }

    private void CenterOnTargetWorkArea()
    {
        if (_ownHwnd == 0)
            return;

        var dpi = VisualTreeHelper.GetDpi(this);
        int pxW = Math.Max(1, (int)Math.Round(ActualWidth * dpi.DpiScaleX));
        int pxH = Math.Max(1, (int)Math.Round(ActualHeight * dpi.DpiScaleY));

        int workW = Math.Max(1, _targetWorkRect.Right - _targetWorkRect.Left);
        int workH = Math.Max(1, _targetWorkRect.Bottom - _targetWorkRect.Top);

        int targetX = _targetWorkRect.Left + Math.Max(0, (workW - pxW) / 2);
        int targetY = _targetWorkRect.Top + Math.Max(0, (workH - pxH) / 2);

        targetX = Math.Clamp(targetX, _targetWorkRect.Left, Math.Max(_targetWorkRect.Left, _targetWorkRect.Right - pxW));
        targetY = Math.Clamp(targetY, _targetWorkRect.Top, Math.Max(_targetWorkRect.Top, _targetWorkRect.Bottom - pxH));

        SetWindowPos(_ownHwnd, HwndTopMost, targetX, targetY, 0, 0, SwpNoSize | SwpNoActivate);
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e)
    {
        string query = SearchBox.Text ?? string.Empty;
        PlaceholderText.Visibility = query.Length == 0 ? Visibility.Visible : Visibility.Collapsed;
        ApplyFilter(query);
    }

    private void ApplyFilter(string query)
    {
        var filtered = QuickCommandCatalog.Filter(_context.Items, query);
        _rows.Clear();

        for (int i = 0; i < filtered.Count; i++)
        {
            var item = filtered[i];
            bool hasShortcut = i < 9;
            bool hasSubtitle = !string.IsNullOrWhiteSpace(item.Subtitle);
            bool hasBadge = !string.IsNullOrWhiteSpace(item.BadgeText);

            _rows.Add(new QuickCommandRow(
                Item: item,
                ShortcutLabel: hasShortcut ? (i + 1).ToString() : null,
                ShortcutVisibility: hasShortcut ? Visibility.Visible : Visibility.Collapsed,
                Title: item.Title,
                Subtitle: item.Subtitle,
                SubtitleVisibility: hasSubtitle ? Visibility.Visible : Visibility.Collapsed,
                BadgeText: item.BadgeText,
                BadgeVisibility: hasBadge ? Visibility.Visible : Visibility.Collapsed,
                PillBackground: item.IsActive ? ActivePillBg : InactivePillBg,
                PillBorder: item.IsActive ? ActivePillBorder : InactivePillBorder,
                PillForeground: item.IsActive ? ActivePillFg : InactivePillFg));
        }

        ResultsList.ItemsSource = null;
        ResultsList.ItemsSource = _rows;

        if (_rows.Count > 0)
        {
            ResultsList.Visibility = Visibility.Visible;
            EmptyStateLabel.Visibility = Visibility.Collapsed;
            ResultsList.SelectedIndex = 0;
            ResultsList.ScrollIntoView(_rows[0]);
        }
        else
        {
            ResultsList.Visibility = Visibility.Collapsed;
            EmptyStateLabel.Visibility = Visibility.Visible;
        }

        ResultCountLabel.Text = $"{_rows.Count}/{_context.Items.Count}";
    }

    private void OnWindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (_isClosing)
            return;

        Key key = e.Key == Key.System ? e.SystemKey : e.Key;

        if (key == Key.Escape)
        {
            e.Handled = true;
            CloseAndRestoreFocus();
            return;
        }

        if (key == Key.Down)
        {
            e.Handled = true;
            MoveSelection(1);
            return;
        }

        if (key == Key.Up)
        {
            e.Handled = true;
            MoveSelection(-1);
            return;
        }

        if (key == Key.Enter)
        {
            e.Handled = true;
            if (ResultsList.SelectedItem is QuickCommandRow selected)
                ExecuteAndClose(selected.Item);
            else if (_rows.Count > 0)
                ExecuteAndClose(_rows[0].Item);
            return;
        }

        int digitIndex = GetDigitIndex(key);
        if (digitIndex >= 0 && digitIndex < _rows.Count)
        {
            bool isAltQuick = Keyboard.Modifiers == ModifierKeys.Alt;
            bool isEmptySearchQuick = Keyboard.Modifiers == ModifierKeys.None && string.IsNullOrEmpty(SearchBox.Text);
            if (isAltQuick || isEmptySearchQuick)
            {
                e.Handled = true;
                ExecuteAndClose(_rows[digitIndex].Item);
            }
        }
    }

    private void MoveSelection(int delta)
    {
        if (_rows.Count == 0)
            return;

        int current = ResultsList.SelectedIndex;
        int next = current < 0
            ? (delta > 0 ? 0 : _rows.Count - 1)
            : (current + delta + _rows.Count) % _rows.Count;

        ResultsList.SelectedIndex = next;
        ResultsList.ScrollIntoView(_rows[next]);
    }

    private void ResultItem_PreviewMouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isClosing)
            return;

        if (sender is ListBoxItem { DataContext: QuickCommandRow row })
        {
            e.Handled = true;
            ExecuteAndClose(row.Item);
        }
    }

    private void EscBadge_MouseLeftButtonUp(object sender, MouseButtonEventArgs e)
    {
        if (_isClosing)
            return;

        e.Handled = true;
        CloseAndRestoreFocus();
    }

    private void CloseAndRestoreFocus()
    {
        if (_isClosing)
            return;

        _isClosing = true;
        TryRestoreForeground(_context.PreviousForegroundHwnd);
        Close();
    }

    private void ExecuteAndClose(QuickCommandItem item)
    {
        if (_isClosing)
            return;

        _isClosing = true;
        Hide();

        nint fgBeforeExecute = GetForegroundWindow();
        try
        {
            item.Execute();
        }
        finally
        {
            nint fgAfterExecute = GetForegroundWindow();
            bool commandFocusedWindow =
                (fgAfterExecute != 0 && fgAfterExecute != fgBeforeExecute && fgAfterExecute != _ownHwnd) ||
                IsToolWindowCommand(item);

            if (!commandFocusedWindow)
                TryRestoreForeground(_context.PreviousForegroundHwnd);

            Close();
        }
    }

    private static bool IsToolWindowCommand(QuickCommandItem item)
    {
        if (item.Category != QuickCommandCategory.Tools)
            return false;

        string id = item.Id ?? string.Empty;
        return id.Contains("inspector", StringComparison.OrdinalIgnoreCase) ||
               id.Contains("settings", StringComparison.OrdinalIgnoreCase) ||
               id.Contains("picker", StringComparison.OrdinalIgnoreCase) ||
               id.Contains("window", StringComparison.OrdinalIgnoreCase) ||
               id.Contains("about", StringComparison.OrdinalIgnoreCase);
    }

    private void TryRestoreForeground(nint hwnd)
    {
        if (hwnd == 0 || hwnd == _ownHwnd)
            return;

        try
        {
            if (IsWindow(hwnd) && IsWindowVisible(hwnd) && !IsIconic(hwnd))
                SetForegroundWindow(hwnd);
        }
        catch
        {
            // Best-effort focus restoration; never throw on stale or protected HWNDs.
        }
    }

    private static int GetDigitIndex(Key key) => key switch
    {
        Key.D1 or Key.NumPad1 => 0,
        Key.D2 or Key.NumPad2 => 1,
        Key.D3 or Key.NumPad3 => 2,
        Key.D4 or Key.NumPad4 => 3,
        Key.D5 or Key.NumPad5 => 4,
        Key.D6 or Key.NumPad6 => 5,
        Key.D7 or Key.NumPad7 => 6,
        Key.D8 or Key.NumPad8 => 7,
        Key.D9 or Key.NumPad9 => 8,
        _ => -1
    };

    private static (RECT WorkRect, uint DpiX, uint DpiY) ResolveTargetMonitorWorkArea(nint previousForegroundHwnd)
    {
        nint hMonitor = 0;
        if (previousForegroundHwnd != 0 && IsWindow(previousForegroundHwnd))
        {
            hMonitor = MonitorFromWindow(previousForegroundHwnd, MonitorDefaultToNearest);
        }
        else if (GetCursorPos(out var cursorPt))
        {
            hMonitor = MonitorFromPoint(cursorPt, MonitorDefaultToNearest);
        }
        else
        {
            hMonitor = MonitorFromPoint(default, MonitorDefaultToNearest);
        }

        var mi = new MONITORINFO { cbSize = Marshal.SizeOf<MONITORINFO>() };
        if (hMonitor != 0 && GetMonitorInfoW(hMonitor, ref mi))
        {
            uint dpiX = 96;
            uint dpiY = 96;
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
            }

            return (mi.rcWork, dpiX, dpiY);
        }

        var fallback = SystemParameters.WorkArea;
        return (new RECT
        {
            Left = (int)Math.Round(fallback.Left),
            Top = (int)Math.Round(fallback.Top),
            Right = (int)Math.Round(fallback.Right),
            Bottom = (int)Math.Round(fallback.Bottom)
        }, 96, 96);
    }

    private static SolidColorBrush FreezeBrush(byte r, byte g, byte b)
    {
        var brush = new SolidColorBrush(Color.FromRgb(r, g, b));
        brush.Freeze();
        return brush;
    }
}
