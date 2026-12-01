using System.ComponentModel;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;

namespace PTViewScale.MiniView;

/// <summary>Owns one thumbnail and floating window on the application's WPF dispatcher.</summary>
public sealed class MiniViewSession : IDisposable
{
    private const int Restore = 9; // SW_RESTORE
    private const uint DwmDestination = 0x01;
    private const uint DwmOpacity = 0x04;
    private const uint DwmVisible = 0x08;
    private const uint DwmClientAreaOnly = 0x10;
    private readonly Func<(nint Hwnd, uint Pid)> _targetFinder;
    private readonly DispatcherTimer _timer;
    private MiniViewWindow? _window;
    private (nint Hwnd, uint Pid) _target;
    private nint _thumbnail;
    private (Int32Rect Bounds, bool Visible, byte Opacity)? _applied;
    private bool _disposed;

    public MiniViewSession(Func<(nint Hwnd, uint Pid)>? targetFinder = null)
    {
        _targetFinder = targetFinder ?? ViewportSession.FindTarget;
        _timer = new DispatcherTimer(DispatcherPriority.Background) { Interval = TimeSpan.FromMilliseconds(350) };
        _timer.Tick += (_, _) => Refresh();
        CurrentStatus = MakeStatus(MiniViewState.Ready, null, null);
    }

    public MiniViewStatus CurrentStatus { get; private set; }
    public MiniViewConfig Config { get; private set; } = new();
    public event EventHandler<MiniViewStatus>? StatusChanged;
    public event EventHandler<MiniViewConfig>? ConfigChanged;

    public bool Open()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_disposed) return false;
        if (_window is not null) return true;

        try { _target = _targetFinder(); }
        catch (Exception e) when (e is Win32Exception or InvalidOperationException)
        {
            Publish(MiniViewState.Error, "target_lookup_failed", "Could not find the Play Together window.");
            return false;
        }

        if (!IsTargetValid())
        {
            End(MiniViewState.Unavailable, "target_not_found", "Play Together is not running.");
            return false;
        }

        var window = new MiniViewWindow();
        _window = window;
        window.CloseRequested += (_, _) => Close();
        window.ReturnToGameRequested += (_, _) => ReturnToGame();
        window.PinToggled += (_, _) => SetAlwaysOnTop(!Config.AlwaysOnTop);
        window.BoundsChanged += (_, _) => SaveBounds();
        window.Closed += (_, _) =>
        {
            if (ReferenceEquals(_window, window)) End(MiniViewState.Ready, "closed", null, closeWindow: false);
        };
        window.SizeChanged += (_, _) => QueueRefresh(window);
        window.DpiChanged += (_, _) => QueueRefresh(window);
        window.SetAlwaysOnTop(Config.AlwaysOnTop);
        window.SetClickThrough(Config.ClickThrough);
        window.SetOpacity(Config.Opacity);
        window.ApplyPlacement(Config, _target.Hwnd);
        window.Show();
        window.StartTrackingBounds();
        _timer.Start();
        Refresh();
        return _window is not null;
    }

    public void Close(string reason = "closed")
    {
        _timer.Dispatcher.VerifyAccess();
        if (!_disposed) End(MiniViewState.Ready, reason, null);
    }

    public bool Toggle()
    {
        if (_window is null) return Open();
        Close();
        return false;
    }

    public void UpdateConfig(MiniViewConfig config)
    {
        _timer.Dispatcher.VerifyAccess();
        ArgumentNullException.ThrowIfNull(config);
        if (_disposed) return;
        config = config with
        {
            SizePreset = Enum.IsDefined(config.SizePreset) ? config.SizePreset : MiniViewSizePreset.Medium,
            Opacity = Enum.IsDefined(config.Opacity) ? config.Opacity : MiniViewOpacity.Percent100
        };
        var previous = Config;
        if (previous == config) return;
        Config = config;
        if (_window is { } window)
        {
            window.SetAlwaysOnTop(config.AlwaysOnTop);
            window.SetClickThrough(config.ClickThrough);
            window.SetOpacity(config.Opacity);
            if (previous.SizePreset != config.SizePreset || previous.SavedLeft != config.SavedLeft
                || previous.SavedTop != config.SavedTop || previous.CustomWidth != config.CustomWidth
                || previous.CustomHeight != config.CustomHeight)
            {
                var bounds = window.GetDesktopBounds();
                window.ApplyPlacement(config with
                {
                    SavedLeft = config.SavedLeft ?? bounds?.X,
                    SavedTop = config.SavedTop ?? bounds?.Y
                }, _target.Hwnd);
            }
        }
        ConfigChanged?.Invoke(this, Config);
        if (_window is not null) Refresh();
        else Publish(CurrentStatus.State, CurrentStatus.ReasonCode, CurrentStatus.Message);
    }

    public void SetAlwaysOnTop(bool onTop) => UpdateConfig(Config with { AlwaysOnTop = onTop });
    public void SetClickThrough(bool enabled) => UpdateConfig(Config with { ClickThrough = enabled });
    public void SetOpacity(MiniViewOpacity opacity) => UpdateConfig(Config with { Opacity = opacity });
    public void SetSizePreset(MiniViewSizePreset preset) => UpdateConfig(Config with { SizePreset = preset, CustomWidth = null, CustomHeight = null });

    public bool ReturnToGame()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_window is null || !IsTargetValid()) return false;
        if (IsIconic(_target.Hwnd)) ShowWindowAsync(_target.Hwnd, Restore);
        return SetForegroundWindow(_target.Hwnd);
    }

    public void Refresh()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_window is not { } window) return;
        if (!IsTargetValid())
        {
            End(MiniViewState.Unavailable, "target_closed", "Play Together closed.");
            return;
        }

        if (IsIconic(_target.Hwnd))
        {
            if (HideThumbnail()) Publish(MiniViewState.Paused, "target_minimized", "Game is minimized — preview paused.");
            return;
        }

        var host = window.GetPreviewBounds();
        if (host.IsEmpty)
        {
            if (HideThumbnail()) Publish(MiniViewState.Ready, null, "Preparing preview…");
            return;
        }

        try
        {
            if (_thumbnail == 0)
            {
                var result = DwmRegisterThumbnail(new WindowInteropHelper(window).Handle, _target.Hwnd, out var thumbnail);
                if (result < 0 || thumbnail == 0)
                {
                    PreviewError("thumbnail_register_failed", "Windows could not start the live preview.");
                    return;
                }
                _thumbnail = thumbnail;
            }

            if (DwmQueryThumbnailSourceSize(_thumbnail, out var source) < 0)
            {
                PreviewError("thumbnail_source_failed", "Windows could not read the preview size.");
                return;
            }

            // DWM's size can include non-client chrome; use the client size when available.
            if (MiniViewWindow.GetClientRect(_target.Hwnd, out var client) && client.Right > 0 && client.Bottom > 0)
                source = new NativeSize { Width = client.Right, Height = client.Bottom };
            var bounds = MiniViewPlacement.FitDestination(host, source.Width, source.Height);
            if (bounds.IsEmpty)
            {
                if (HideThumbnail()) Publish(MiniViewState.Unavailable, "empty_source", "The game has no visible preview area.");
                return;
            }

            if (ApplyThumbnail(bounds, true)) Publish(MiniViewState.Live, null, null);
        }
        catch (Exception e) when (e is DllNotFoundException or EntryPointNotFoundException)
        {
            PreviewError("dwm_unavailable", "Windows live preview is unavailable.");
        }
    }

    private void QueueRefresh(MiniViewWindow window) => window.Dispatcher.BeginInvoke(DispatcherPriority.Loaded, new Action(() =>
    {
        if (ReferenceEquals(_window, window)) Refresh();
    }));

    private void SaveBounds()
    {
        if (_window is not { } window || window.GetDesktopBounds() is not Int32Rect bounds) return;
        var preset = MiniViewPlacement.GetPresetSize(Config.SizePreset);
        var updated = Config with
        {
            SavedLeft = bounds.X,
            SavedTop = bounds.Y,
            CustomWidth = Math.Abs(window.ActualWidth - preset.Width) < 1 ? null : window.ActualWidth,
            CustomHeight = Math.Abs(window.ActualHeight - preset.Height - MiniViewPlacement.HeaderHeight) < 1 ? null : window.ActualHeight
        };
        if (updated == Config) return;
        Config = updated;
        ConfigChanged?.Invoke(this, Config);
    }

    private bool IsTargetValid() => _target.Hwnd != 0 && _target.Pid != 0 && IsWindow(_target.Hwnd)
        && GetWindowThreadProcessId(_target.Hwnd, out uint pid) != 0 && pid == _target.Pid;

    private bool HideThumbnail() => _thumbnail == 0 || ApplyThumbnail(_applied?.Bounds ?? Int32Rect.Empty, false);

    private bool ApplyThumbnail(Int32Rect bounds, bool visible)
    {
        var opacity = (byte)Math.Round(255 * (double)Config.Opacity / 100);
        var update = (bounds, visible, opacity);
        if (_applied == update) return true;
        var properties = new ThumbnailProperties
        {
            Flags = DwmOpacity | DwmVisible | DwmClientAreaOnly | (visible ? DwmDestination : 0),
            Destination = new MiniViewWindow.NativeRect
            {
                Left = bounds.X, Top = bounds.Y, Right = bounds.X + bounds.Width, Bottom = bounds.Y + bounds.Height
            },
            Opacity = opacity,
            Visible = visible,
            SourceClientAreaOnly = true
        };
        if (DwmUpdateThumbnailProperties(_thumbnail, ref properties) < 0)
        {
            PreviewError("thumbnail_update_failed", "Windows could not update the live preview.");
            return false;
        }
        _applied = update;
        return true;
    }

    private void PreviewError(string reason, string message)
    {
        ReleaseThumbnail();
        Publish(MiniViewState.Error, reason, message);
    }

    private void End(MiniViewState state, string? reason, string? message, bool closeWindow = true)
    {
        _timer.Stop();
        ReleaseThumbnail();
        var window = _window;
        _window = null;
        _target = default;
        if (closeWindow) window?.Close();
        Publish(state, reason, message);
    }

    private void ReleaseThumbnail()
    {
        if (_thumbnail != 0) DwmUnregisterThumbnail(_thumbnail);
        _thumbnail = 0;
        _applied = null;
    }

    private MiniViewStatus MakeStatus(MiniViewState state, string? reason, string? message) => new(
        state, _window is not null, _target.Hwnd, _target.Pid, reason, message,
        Config.ClickThrough, Config.AlwaysOnTop, Config.SizePreset, Config.Opacity);

    private void Publish(MiniViewState state, string? reason, string? message)
    {
        var status = MakeStatus(state, reason, message);
        if (CurrentStatus == status) return;
        CurrentStatus = status;
        _window?.ShowStatus(status);
        StatusChanged?.Invoke(this, status);
    }

    public void Dispose()
    {
        _timer.Dispatcher.VerifyAccess();
        if (_disposed) return;
        _disposed = true;
        End(MiniViewState.Disabled, "disposed", null);
    }

    [StructLayout(LayoutKind.Sequential)]
    private struct NativeSize { public int Width, Height; }

    [StructLayout(LayoutKind.Sequential)]
    private struct ThumbnailProperties
    {
        public uint Flags;
        public MiniViewWindow.NativeRect Destination;
        public MiniViewWindow.NativeRect Source;
        public byte Opacity;
        [MarshalAs(UnmanagedType.Bool)] public bool Visible;
        [MarshalAs(UnmanagedType.Bool)] public bool SourceClientAreaOnly;
    }

    [DllImport("dwmapi.dll")] private static extern int DwmRegisterThumbnail(nint destination, nint source, out nint thumbnail);
    [DllImport("dwmapi.dll")] private static extern int DwmQueryThumbnailSourceSize(nint thumbnail, out NativeSize size);
    [DllImport("dwmapi.dll")] private static extern int DwmUpdateThumbnailProperties(nint thumbnail, ref ThumbnailProperties properties);
    [DllImport("dwmapi.dll")] private static extern int DwmUnregisterThumbnail(nint thumbnail);
    [DllImport("user32.dll")] private static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] private static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] private static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll")] private static extern bool ShowWindowAsync(nint hwnd, int command);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(nint hwnd);
}
