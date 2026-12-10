using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;

namespace PTViewScale.Backdrop;

public partial class AmbientBackdropWindow : Window
{
    const int GwlExStyle = -20;
    const long WsExTransparent = 0x00000020L;
    const long WsExToolWindow = 0x00000080L;
    const long WsExNoActivate = 0x08000000L;

    const uint SwpNoSize = 0x0001;
    const uint SwpNoMove = 0x0002;
    const uint SwpNoZOrder = 0x0004;
    const uint SwpNoActivate = 0x0010;
    const uint SwpFrameChanged = 0x0020;
    const uint SwpNoOwnerZOrder = 0x0200;

    static readonly Color DefaultObsidianColor = Color.FromRgb(0x09, 0x0C, 0x10);

    readonly SolidColorBrush _fillBrush = new(DefaultObsidianColor);
    bool _clickThrough = true;
    double _opacity = 0.80;

    public AmbientBackdropWindow()
    {
        InitializeComponent();
        _fillBrush.Opacity = AmbientBackdropOptions.ClampOpacity(_opacity);
        BackdropSurface.Background = _fillBrush;
        SourceInitialized += OnSourceInitialized;
    }

    public nint Handle => new WindowInteropHelper(this).Handle;

    public void SetAppearance(double opacity, bool clickThrough, string? hexColor = null)
    {
        _opacity = AmbientBackdropOptions.ClampOpacity(opacity);
        _clickThrough = clickThrough;

        _fillBrush.Color = ParseRgbColor(hexColor);
        _fillBrush.Opacity = _opacity;

        nint hwnd = Handle;
        if (hwnd != 0)
            ApplyExtendedStyles(hwnd);
    }

    public void ApplyPhysicalBounds(int left, int top, int width, int height, nint insertAfterTargetHwnd)
    {
        nint hwnd = Handle;
        if (hwnd == 0)
            return;

        int safeWidth = Math.Max(1, width);
        int safeHeight = Math.Max(1, height);
        uint flags = SwpNoActivate | SwpNoOwnerZOrder;
        nint insertAfter = insertAfterTargetHwnd;

        if (insertAfter == 0 || insertAfter == hwnd || !IsWindow(insertAfter))
        {
            insertAfter = 0;
            flags |= SwpNoZOrder;
        }

        SetWindowPos(hwnd, insertAfter, left, top, safeWidth, safeHeight, flags);
    }

    internal void PrepareForMonitor(int left, int top)
    {
        nint hwnd = new WindowInteropHelper(this).EnsureHandle();
        if (hwnd != 0)
            SetWindowPos(hwnd, 0, left, top, 1, 1, SwpNoZOrder | SwpNoActivate | SwpNoOwnerZOrder);
    }

    void OnSourceInitialized(object? sender, EventArgs e)
    {
        nint hwnd = Handle;
        if (hwnd != 0)
            ApplyExtendedStyles(hwnd);
    }

    void ApplyExtendedStyles(nint hwnd)
    {
        long exStyle = GetWindowLongPtrCompat(hwnd, GwlExStyle);
        exStyle |= WsExToolWindow | WsExNoActivate;
        if (_clickThrough)
            exStyle |= WsExTransparent;
        else
            exStyle &= ~WsExTransparent;

        SetWindowLongPtrCompat(hwnd, GwlExStyle, exStyle);
        SetWindowPos(
            hwnd,
            0,
            0,
            0,
            0,
            0,
            SwpNoMove | SwpNoSize | SwpNoZOrder | SwpNoActivate | SwpNoOwnerZOrder | SwpFrameChanged);
    }

    static Color ParseRgbColor(string? hexColor)
    {
        if (string.IsNullOrWhiteSpace(hexColor))
            return DefaultObsidianColor;

        try
        {
            string normalized = hexColor.Trim();
            if (!normalized.StartsWith('#'))
                normalized = "#" + normalized;

            if (ColorConverter.ConvertFromString(normalized) is Color parsed)
                return Color.FromRgb(parsed.R, parsed.G, parsed.B);
        }
        catch
        {
            // Fall back to default obsidian fill on malformed color strings.
        }

        return DefaultObsidianColor;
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

    [DllImport("user32.dll")]
    static extern bool IsWindow(nint hWnd);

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
