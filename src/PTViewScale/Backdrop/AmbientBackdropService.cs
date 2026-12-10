using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Threading;
using PTViewScale.WindowInspection;

namespace PTViewScale.Backdrop;

public sealed class AmbientBackdropService : IDisposable
{
    const uint MonitorDefaultToNearest = 2;
    const int GwlExStyle = -20;
    const long WsExTransparent = 0x00000020L;
    const long WsExToolWindow = 0x00000080L;
    const long WsExNoActivate = 0x08000000L;

    readonly object _sync = new();
    readonly Dispatcher _dispatcher;

    AmbientBackdropWindow? _window;
    WindowEventMonitor? _eventMonitor;
    AmbientBackdropOptions _options = new();
    AmbientBackdropState _state = new(false, 0, 0.80, true, null);
    nint _targetHwnd;
    uint _targetPid;
    bool _disposed;

    public AmbientBackdropService(Dispatcher? dispatcher = null)
    {
        _dispatcher = dispatcher ?? Application.Current?.Dispatcher ?? Dispatcher.CurrentDispatcher;
    }

    public AmbientBackdropState CurrentState
    {
        get
        {
            lock (_sync)
            {
                return _state;
            }
        }
    }

    public event Action<AmbientBackdropState>? StateChanged;

    public void ShowForTarget(nint targetHwnd, AmbientBackdropOptions options)
    {
        if (options is null || !options.Enabled || AmbientBackdropOptions.ClampOpacity(options.Opacity) <= 0.01)
        {
            lock (_sync)
            {
                if (options is not null)
                    _options = options;
            }
            Hide("disabled");
            return;
        }

        lock (_sync)
        {
            if (_disposed)
                return;
            _options = options;
        }

        if (!IsTargetWindowEligible(targetHwnd, out uint targetPid))
        {
            Hide("invalid_target");
            return;
        }

        if (!TryGetMonitorBounds(targetHwnd, out RECT monitorRect))
        {
            Hide("monitor_unavailable");
            return;
        }

        double clampedOpacity = AmbientBackdropOptions.ClampOpacity(options.Opacity);
        AmbientBackdropState? published = null;

        InvokeOnDispatcher(() =>
        {
            lock (_sync)
            {
                if (_disposed)
                    return;
            }

            if (!IsTargetWindowEligible(targetHwnd, out uint verifiedPid) || verifiedPid != targetPid)
            {
                HideOnDispatcher("invalid_target");
                return;
            }

            var window = EnsureWindowOnDispatcher();
            if (window.Handle == targetHwnd)
            {
                HideOnDispatcher("invalid_target");
                return;
            }

            int width = Math.Max(1, monitorRect.Right - monitorRect.Left);
            int height = Math.Max(1, monitorRect.Bottom - monitorRect.Top);

            window.SetAppearance(clampedOpacity, options.ClickThrough, options.HexColor);
            if (!window.IsVisible)
            {
                window.PrepareForMonitor(monitorRect.Left, monitorRect.Top);
                window.Show();
            }
            window.ApplyPhysicalBounds(monitorRect.Left, monitorRect.Top, width, height, targetHwnd);

            EnsureEventMonitorOnDispatcher(targetHwnd);

            lock (_sync)
            {
                if (_disposed)
                    return;

                _targetHwnd = targetHwnd;
                _targetPid = targetPid;
                _state = new AmbientBackdropState(
                    IsVisible: true,
                    TargetHwnd: targetHwnd,
                    Opacity: clampedOpacity,
                    ClickThrough: options.ClickThrough,
                    LastReason: "shown");
                published = _state;
            }
        });

        if (published is not null)
            PublishState(published);
    }

    public void UpdateOptions(AmbientBackdropOptions options)
    {
        if (options is null)
        {
            Hide("disabled");
            return;
        }

        double clampedOpacity = AmbientBackdropOptions.ClampOpacity(options.Opacity);
        if (!options.Enabled || clampedOpacity <= 0.01)
        {
            lock (_sync)
            {
                _options = options;
            }
            Hide("disabled");
            return;
        }

        bool isActive;
        nint targetHwnd;
        lock (_sync)
        {
            if (_disposed)
                return;
            _options = options;
            isActive = _state.IsVisible && _targetHwnd != 0;
            targetHwnd = _targetHwnd;
        }

        if (!isActive)
            return;

        AmbientBackdropState? published = null;
        InvokeOnDispatcher(() =>
        {
            lock (_sync)
            {
                if (_disposed || !_state.IsVisible || _window is null)
                    return;
            }

            _window.SetAppearance(clampedOpacity, options.ClickThrough, options.HexColor);

            lock (_sync)
            {
                if (_disposed || !_state.IsVisible)
                    return;

                _state = new AmbientBackdropState(
                    IsVisible: true,
                    TargetHwnd: targetHwnd,
                    Opacity: clampedOpacity,
                    ClickThrough: options.ClickThrough,
                    LastReason: "options_updated");
                published = _state;
            }
        });

        if (published is not null)
            PublishState(published);
    }

    public void RestackBehindTarget()
    {
        nint targetHwnd;
        uint expectedPid;
        lock (_sync)
        {
            if (_disposed || !_state.IsVisible || _targetHwnd == 0)
                return;
            targetHwnd = _targetHwnd;
            expectedPid = _targetPid;
        }

        if (!IsWindow(targetHwnd))
        {
            Hide("target_closed");
            return;
        }

        if (IsIconic(targetHwnd))
        {
            Hide("target_minimized");
            return;
        }

        if (!IsWindowVisible(targetHwnd))
        {
            Hide("target_hidden");
            return;
        }

        if (GetWindowThreadProcessId(targetHwnd, out uint currentPid) == 0 || currentPid == 0 || currentPid != expectedPid)
        {
            Hide("target_identity_changed");
            return;
        }

        if (!TryGetMonitorBounds(targetHwnd, out RECT monitorRect))
        {
            Hide("monitor_unavailable");
            return;
        }

        InvokeOnDispatcher(() =>
        {
            AmbientBackdropWindow? window;
            lock (_sync)
            {
                if (_disposed || !_state.IsVisible || _targetHwnd != targetHwnd)
                    return;
                window = _window;
            }

            if (window is null || window.Handle == 0 || !IsWindow(window.Handle))
            {
                HideOnDispatcher("backdrop_closed");
                return;
            }

            int width = Math.Max(1, monitorRect.Right - monitorRect.Left);
            int height = Math.Max(1, monitorRect.Bottom - monitorRect.Top);
            window.ApplyPhysicalBounds(monitorRect.Left, monitorRect.Top, width, height, targetHwnd);
        });
    }

    public void Hide(string reason = "manual")
    {
        AmbientBackdropState? published = null;

        if (_dispatcher.CheckAccess())
        {
            published = HideOnDispatcher(reason);
        }
        else if (!_dispatcher.HasShutdownStarted && !_dispatcher.HasShutdownFinished)
        {
            InvokeOnDispatcher(() => published = HideOnDispatcher(reason));
        }
        else
        {
            lock (_sync)
            {
                StopEventMonitorLocked();
                published = TransitionToHiddenLocked(reason);
            }
        }

        if (published is not null)
            PublishState(published);
    }

    public void Dispose()
    {
        AmbientBackdropState? published = null;

        lock (_sync)
        {
            if (_disposed)
                return;
            _disposed = true;
        }

        try
        {
            if (_dispatcher.CheckAccess())
            {
                published = CloseAndCleanupOnDispatcher("disposed");
            }
            else if (!_dispatcher.HasShutdownStarted && !_dispatcher.HasShutdownFinished)
            {
                _dispatcher.Invoke(() => published = CloseAndCleanupOnDispatcher("disposed"));
            }
            else
            {
                lock (_sync)
                {
                    StopEventMonitorLocked();
                    _window = null;
                    published = TransitionToHiddenLocked("disposed");
                }
            }
        }
        catch
        {
            lock (_sync)
            {
                StopEventMonitorLocked();
                _window = null;
                published = TransitionToHiddenLocked("disposed");
            }
        }

        if (published is not null)
            PublishState(published);
    }

    public static (bool Ok, string Summary) RunSelfCheck()
    {
        try
        {
            if (AmbientBackdropOptions.ClampOpacity(-1.0) != 0.0)
                return (false, "ClampOpacity(-1.0) did not return 0.0.");
            if (Math.Abs(AmbientBackdropOptions.ClampOpacity(0.8) - 0.8) > 1e-9)
                return (false, "ClampOpacity(0.8) did not return 0.8.");
            if (AmbientBackdropOptions.ClampOpacity(1.0) != 0.95)
                return (false, "ClampOpacity(1.0) did not return 0.95.");
            if (AmbientBackdropOptions.ClampOpacity(double.NaN) != 0.0)
                return (false, "ClampOpacity(NaN) did not return 0.0.");

            bool staOk = false;
            string staMessage = "STA self-check did not complete.";

            var thread = new Thread(() =>
            {
                Dispatcher? staDispatcher = null;
                AmbientBackdropService? service = null;
                AmbientBackdropWindow? window = null;

                try
                {
                    staDispatcher = Dispatcher.CurrentDispatcher;
                    service = new AmbientBackdropService(staDispatcher);

                    service.ShowForTarget(0, new AmbientBackdropOptions(Enabled: true, Opacity: 0.8, ClickThrough: true));
                    if (service.CurrentState.IsVisible || service.CurrentState.TargetHwnd != 0)
                    {
                        staMessage = "ShowForTarget(0, ...) did not remain hidden.";
                        return;
                    }

                    service.Hide("self_check_1");
                    service.Hide("self_check_2");
                    service.Dispose();
                    service.Dispose();

                    if (service.CurrentState.IsVisible)
                    {
                        staMessage = "Service remained visible after Hide/Dispose.";
                        return;
                    }

                    window = new AmbientBackdropWindow();
                    window.SetAppearance(0.0, clickThrough: true);
                    window.Show();

                    nint hwnd = window.Handle;
                    if (hwnd == 0 || !IsWindow(hwnd))
                    {
                        staMessage = "AmbientBackdropWindow failed to create a valid HWND.";
                        return;
                    }

                    long exStyle = GetWindowLongPtrCompat(hwnd, GwlExStyle);
                    if ((exStyle & WsExToolWindow) == 0 || (exStyle & WsExNoActivate) == 0 || (exStyle & WsExTransparent) == 0)
                    {
                        staMessage = $"Missing expected WS_EX flags on initial show (0x{exStyle:X}).";
                        return;
                    }

                    window.SetAppearance(0.0, clickThrough: false);
                    long exStyleNoClickThrough = GetWindowLongPtrCompat(hwnd, GwlExStyle);
                    if ((exStyleNoClickThrough & WsExTransparent) != 0)
                    {
                        staMessage = "WS_EX_TRANSPARENT was not cleared when ClickThrough=false.";
                        return;
                    }

                    window.Close();
                    window = null;

                    if (IsWindow(hwnd))
                    {
                        staMessage = "AmbientBackdropWindow HWND remained alive after Close().";
                        return;
                    }

                    staOk = true;
                    staMessage = "ClampOpacity, ShowForTarget(0), idempotent Hide/Dispose, and WPF WS_EX_* lifecycle passed.";
                }
                catch (Exception ex)
                {
                    staMessage = $"STA self-check threw {ex.GetType().Name}: {ex.Message}";
                }
                finally
                {
                    try { window?.Close(); } catch { }
                    try { service?.Dispose(); } catch { }
                    try { staDispatcher?.InvokeShutdown(); } catch { }
                }
            });

            thread.SetApartmentState(ApartmentState.STA);
            thread.IsBackground = true;
            thread.Name = "AmbientBackdrop-SelfCheck";
            thread.Start();

            if (!thread.Join(TimeSpan.FromSeconds(5)))
                return (false, "STA self-check timed out.");

            return (staOk, staMessage);
        }
        catch (Exception ex)
        {
            return (false, $"RunSelfCheck failed: {ex.GetType().Name}: {ex.Message}");
        }
    }

    AmbientBackdropWindow EnsureWindowOnDispatcher()
    {
        if (_window is not null && _window.Handle != 0 && IsWindow(_window.Handle))
            return _window;

        if (_window is not null)
        {
            _window.Closed -= OnBackdropWindowClosed;
            _window = null;
        }

        var window = new AmbientBackdropWindow();
        window.Closed += OnBackdropWindowClosed;
        _window = window;
        return window;
    }

    void EnsureEventMonitorOnDispatcher(nint targetHwnd)
    {
        if (_eventMonitor is null)
        {
            _eventMonitor = new WindowEventMonitor(_dispatcher, debounceMs: 30);
            _eventMonitor.TargetWindowChanged += OnTargetWindowChanged;
            _eventMonitor.TargetDestroyed += OnTargetDestroyed;
        }

        if (_eventMonitor.IsRunning)
            _eventMonitor.UpdateTarget(targetHwnd);
        else
            _eventMonitor.Start(targetHwnd);
    }

    AmbientBackdropState? HideOnDispatcher(string reason)
    {
        lock (_sync)
        {
            StopEventMonitorLocked();
        }

        if (_window is not null)
        {
            try
            {
                if (_window.IsVisible)
                    _window.Hide();
            }
            catch
            {
                // Window may already be closing or closed.
            }
        }

        lock (_sync)
        {
            return TransitionToHiddenLocked(reason);
        }
    }

    AmbientBackdropState? CloseAndCleanupOnDispatcher(string reason)
    {
        lock (_sync)
        {
            StopEventMonitorLocked();
        }

        var window = _window;
        _window = null;
        if (window is not null)
        {
            window.Closed -= OnBackdropWindowClosed;
            try
            {
                window.Close();
            }
            catch
            {
                // Guaranteed not to throw during teardown.
            }
        }

        lock (_sync)
        {
            return TransitionToHiddenLocked(reason);
        }
    }

    void StopEventMonitorLocked()
    {
        if (_eventMonitor is null)
            return;

        _eventMonitor.TargetWindowChanged -= OnTargetWindowChanged;
        _eventMonitor.TargetDestroyed -= OnTargetDestroyed;
        try
        {
            _eventMonitor.Dispose();
        }
        catch
        {
            // Ignore hook teardown errors.
        }
        _eventMonitor = null;
    }

    AmbientBackdropState? TransitionToHiddenLocked(string reason)
    {
        bool wasVisible = _state.IsVisible || _targetHwnd != 0;
        _targetHwnd = 0;
        _targetPid = 0;

        double clampedOpacity = AmbientBackdropOptions.ClampOpacity(_options.Opacity);
        var next = new AmbientBackdropState(
            IsVisible: false,
            TargetHwnd: 0,
            Opacity: clampedOpacity,
            ClickThrough: _options.ClickThrough,
            LastReason: reason);

        if (!wasVisible && _state == next)
            return null;

        _state = next;
        return next;
    }

    void OnTargetWindowChanged(object? sender, uint eventType) => RestackBehindTarget();

    void OnTargetDestroyed(object? sender, EventArgs e) => Hide("target_destroyed");

    void OnBackdropWindowClosed(object? sender, EventArgs e)
    {
        if (sender is AmbientBackdropWindow closedWindow)
            closedWindow.Closed -= OnBackdropWindowClosed;

        AmbientBackdropState? published;
        lock (_sync)
        {
            if (ReferenceEquals(_window, sender))
                _window = null;
            StopEventMonitorLocked();
            published = TransitionToHiddenLocked("window_closed");
        }

        if (published is not null)
            PublishState(published);
    }

    void InvokeOnDispatcher(Action action)
    {
        if (_dispatcher.CheckAccess())
        {
            action();
            return;
        }

        if (_dispatcher.HasShutdownStarted || _dispatcher.HasShutdownFinished)
            return;

        try
        {
            _dispatcher.Invoke(action);
        }
        catch (TaskCanceledException)
        {
            // Dispatcher shut down while queued.
        }
    }

    void PublishState(AmbientBackdropState state)
    {
        try
        {
            StateChanged?.Invoke(state);
        }
        catch
        {
            // Never let subscriber exceptions break backdrop safety cleanup.
        }
    }

    static bool IsTargetWindowEligible(nint targetHwnd, out uint pid)
    {
        pid = 0;
        if (targetHwnd == 0 || !IsWindow(targetHwnd) || !IsWindowVisible(targetHwnd) || IsIconic(targetHwnd))
            return false;

        return GetWindowThreadProcessId(targetHwnd, out pid) != 0 && pid != 0;
    }

    static bool TryGetMonitorBounds(nint targetHwnd, out RECT monitorRect)
    {
        monitorRect = default;
        nint hMonitor = MonitorFromWindow(targetHwnd, MonitorDefaultToNearest);
        if (hMonitor == 0)
            return false;

        var info = new MONITORINFO { cbSize = (uint)Marshal.SizeOf<MONITORINFO>() };
        if (!GetMonitorInfoW(hMonitor, ref info))
            return false;

        monitorRect = info.rcMonitor;
        return monitorRect.Right > monitorRect.Left && monitorRect.Bottom > monitorRect.Top;
    }

    static long GetWindowLongPtrCompat(nint hwnd, int index) =>
        IntPtr.Size == 8 ? GetWindowLongPtr64(hwnd, index).ToInt64() : GetWindowLong32(hwnd, index);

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
    static extern bool IsWindow(nint hWnd);

    [DllImport("user32.dll")]
    static extern bool IsWindowVisible(nint hWnd);

    [DllImport("user32.dll")]
    static extern bool IsIconic(nint hWnd);

    [DllImport("user32.dll")]
    static extern uint GetWindowThreadProcessId(nint hWnd, out uint lpdwProcessId);

    [DllImport("user32.dll")]
    static extern nint MonitorFromWindow(nint hwnd, uint dwFlags);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool GetMonitorInfoW(nint hMonitor, ref MONITORINFO lpmi);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW")]
    static extern nint GetWindowLongPtr64(nint hWnd, int nIndex);

    [DllImport("user32.dll", EntryPoint = "GetWindowLongW")]
    static extern int GetWindowLong32(nint hWnd, int nIndex);
}
