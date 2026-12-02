using System.Runtime.InteropServices;
using System.Windows.Threading;

namespace PTViewScale.WindowInspection;

internal sealed class WindowEventMonitor : IDisposable
{
    const uint WinEventOutOfContext = 0x0000;
    const uint EventSystemForeground = 0x0003;
    const uint EventSystemMoveSizeStart = 0x000A;
    const uint EventSystemMoveSizeEnd = 0x000B;
    const uint EventSystemMinimizeStart = 0x0016;
    const uint EventSystemMinimizeEnd = 0x0017;
    const uint EventObjectDestroy = 0x8001;
    const uint EventObjectLocationChange = 0x800B;
    const int ObjidWindow = 0;
    const int ChildIdSelf = 0;

    delegate void WinEventDelegate(
        nint hWinEventHook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime);

    [DllImport("user32.dll")]
    static extern nint SetWinEventHook(
        uint eventMin,
        uint eventMax,
        nint hmodWinEventProc,
        WinEventDelegate lpfnWinEventProc,
        uint idProcess,
        uint idThread,
        uint dwFlags);

    [DllImport("user32.dll")]
    static extern bool UnhookWinEvent(nint hWinEventHook);

    readonly WinEventDelegate _hookDelegate;
    readonly Dispatcher _dispatcher;
    readonly DispatcherTimer _debounceTimer;
    nint _systemHook;
    nint _objectHook;
    nint _targetHwnd;
    uint _pendingEventType;
    bool _disposed;

    public WindowEventMonitor(Dispatcher? dispatcher = null, int debounceMs = 100)
    {
        _hookDelegate = OnWinEvent;
        _dispatcher = dispatcher ?? Dispatcher.CurrentDispatcher;
        _debounceTimer = new DispatcherTimer(DispatcherPriority.Background, _dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(Math.Max(20, debounceMs))
        };
        _debounceTimer.Tick += OnDebounceTick;
    }

    public bool IsRunning => _systemHook != 0 || _objectHook != 0;

    public event EventHandler<uint>? TargetWindowChanged;
    public event EventHandler? TargetDestroyed;

    public void Start(nint targetHwnd)
    {
        if (_disposed) throw new ObjectDisposedException(nameof(WindowEventMonitor));
        _targetHwnd = targetHwnd;
        if (IsRunning) return;

        _systemHook = SetWinEventHook(
            EventSystemForeground,
            EventSystemMinimizeEnd,
            0,
            _hookDelegate,
            0,
            0,
            WinEventOutOfContext);

        _objectHook = SetWinEventHook(
            EventObjectDestroy,
            EventObjectLocationChange,
            0,
            _hookDelegate,
            0,
            0,
            WinEventOutOfContext);
    }

    public void UpdateTarget(nint targetHwnd) => _targetHwnd = targetHwnd;

    public void Stop()
    {
        _debounceTimer.Stop();
        if (_systemHook != 0)
        {
            UnhookWinEvent(_systemHook);
            _systemHook = 0;
        }
        if (_objectHook != 0)
        {
            UnhookWinEvent(_objectHook);
            _objectHook = 0;
        }
    }

    public void Dispose()
    {
        if (_disposed) return;
        _disposed = true;
        Stop();
        _debounceTimer.Tick -= OnDebounceTick;
    }

    void OnWinEvent(
        nint hWinEventHook,
        uint eventType,
        nint hwnd,
        int idObject,
        int idChild,
        uint dwEventThread,
        uint dwmsEventTime)
    {
        if (_disposed || _targetHwnd == 0) return;

        bool isRelevant = eventType switch
        {
            EventSystemForeground => true,
            EventSystemMoveSizeStart or EventSystemMoveSizeEnd or EventSystemMinimizeStart or EventSystemMinimizeEnd
                => hwnd == _targetHwnd,
            EventObjectDestroy or EventObjectLocationChange
                => hwnd == _targetHwnd && idObject == ObjidWindow && idChild == ChildIdSelf,
            _ => false
        };

        if (!isRelevant) return;

        if (eventType == EventObjectDestroy)
        {
            _dispatcher.BeginInvoke(() =>
            {
                if (_disposed) return;
                _debounceTimer.Stop();
                TargetDestroyed?.Invoke(this, EventArgs.Empty);
            });
            return;
        }

        _pendingEventType = eventType;
        _dispatcher.BeginInvoke(() =>
        {
            if (_disposed) return;
            _debounceTimer.Stop();
            _debounceTimer.Start();
        });
    }

    void OnDebounceTick(object? sender, EventArgs e)
    {
        _debounceTimer.Stop();
        if (_disposed) return;
        TargetWindowChanged?.Invoke(this, _pendingEventType);
    }
}
