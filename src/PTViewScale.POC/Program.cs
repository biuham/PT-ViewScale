using System.ComponentModel;
using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

Native.EnablePerMonitorV2();

try
{
    if (args is ["--internal-fixture", ..])
        return SelfResizeVerifier.RunFixture(args[1..]);
    if (args is ["--internal-watchdog", ..])
        return SelfResizeVerifier.RunWatchdog(args[1..]);
    if (args is ["--internal-crash-coordinator", ..])
        return SelfResizeVerifier.RunCrashCoordinator(args[1..]);
    if (args is ["--internal-display-watchdog", ..])
        return DisplaySwitchVerifier.RunDisplayWatchdog(args[1..]);
    if (args is ["--internal-display-crash-coordinator", ..])
        return DisplaySwitchVerifier.RunDisplayCrashCoordinator(args[1..]);
    if (args is ["--internal-probe-watchdog", ..])
        return GameProbeVerifier.RunProbeWatchdog(args[1..]);
    if (args is ["--internal-hung-fixture", ..])
        return FrameHoldVerifier.RunHungFixture(args[1..]);

    object output = args switch
    {
        ["info"] => new
        {
            os = Environment.OSVersion.ToString(),
            architecture = RuntimeInformation.ProcessArchitecture.ToString(),
            callerDpiAwareness = Native.Awareness(Native.GetThreadDpiAwarenessContext()),
            isPerMonitorV2 = Native.IsPerMonitorV2(Native.GetThreadDpiAwarenessContext())
        },
        ["list-monitors"] => Native.Monitors(),
        ["list-windows"] => Native.Windows(),
        ["list-modes"] => Native.Modes(null),
        ["list-modes", "--device", var device] when !string.IsNullOrWhiteSpace(device) => Native.Modes(device),
        ["inspect-window", "--hwnd", var handle] => Native.Inspect(Native.ParseHandle(handle)),
        ["verify-self-resize", ..] => SelfResizeVerifier.RunVerify(args[1..], borderless: false),
        ["verify-self-borderless", ..] => SelfResizeVerifier.RunVerify(args[1..], borderless: true),
        ["validate-modes"] => SelfResizeVerifier.RunValidateModes(null),
        ["validate-modes", "--device", var device] when !string.IsNullOrWhiteSpace(device) => SelfResizeVerifier.RunValidateModes(device),
        ["verify-display-switch", ..] => DisplaySwitchVerifier.RunVerifyDisplaySwitch(args[1..]),
        ["probe-window", ..] => GameProbeVerifier.RunProbeWindow(args[1..]),
        ["verify-frame-hold", ..] => FrameHoldVerifier.RunVerify(args[1..]),
        _ => throw new ArgumentException("Usage: info | list-monitors | list-windows | list-modes [--device <GDI-source>] | inspect-window --hwnd <handle> | verify-self-resize [--scenario normal|timeout|crash|mismatch|all] [--width <w>] [--height <h>] [--timeout-ms <ms>] [--artifact-dir <dir>] | verify-self-borderless [--scenario normal|timeout|crash|mismatch|all] [--width <w>] [--height <h>] [--timeout-ms <ms>] [--artifact-dir <dir>] | validate-modes [--device <GDI-source>] | verify-display-switch [--scenario normal|panic|timeout|crash|mismatch|all] [--width <w>] [--height <h>] [--timeout-ms <ms>] [--artifact-dir <dir>] | probe-window --hwnd <handle> --pid <pid> --start-time-utc <iso> --class-name <class> --mode resize|borderless|display --width <w> --height <h> --artifact-dir <dir> [--timeout-ms <ms>] [--settle-ms <ms>] | verify-frame-hold [--app-exe <path>]")
    };
    Console.WriteLine(JsonSerializer.Serialize(output));
    return 0;
}
catch (Exception ex)
{
    Console.Error.WriteLine(ex.Message);
    return 1;
}

static class Native
{
    public const int ErrorSuccess = 0;
    public const int ErrorInsufficientBuffer = 122;
    public const uint QdcOnlyActivePaths = 0x00000002;
    public const uint QdcVirtualModeAware = 0x00000010;
    public const uint DwmwaExtendedFrameBounds = 9;
    public const uint SwpNoSize = 0x0001;
    public const uint SwpNoMove = 0x0002;
    public const uint SwpNoZOrder = 0x0004;
    public const uint SwpNoActivate = 0x0010;
    public const uint SwpFrameChanged = 0x0020;
    public const uint SmtoAbortIfHung = 0x0002;
    public const uint WmNull = 0x0000;
    public const uint WmClose = 0x0010;
    public const uint WmDestroy = 0x0002;
    public const uint WmTimer = 0x0113;
    public const uint WmHotkey = 0x0312;
    public const uint ModAlt = 0x0001;
    public const uint ModControl = 0x0002;
    public const uint ModShift = 0x0004;
    public const uint ModNoRepeat = 0x4000;
    public const int ErrorHotkeyAlreadyRegistered = 1409;
    public const uint WsOverlappedWindow = 0x00CF0000;
    public const uint WsCaption = 0x00C00000;
    public const uint WsThickFrame = 0x00040000;
    public const uint WsMinimizeBox = 0x00020000;
    public const uint WsMaximizeBox = 0x00010000;
    public const uint WsSysMenu = 0x00080000;
    public const uint WsExDlgModalFrame = 0x00000001;
    public const uint WsExWindowEdge = 0x00000100;
    public const uint WsExClientEdge = 0x00000200;
    public const uint WsExStaticEdge = 0x00020000;
    public const uint WsVisible = 0x10000000;
    public const uint CdsTest = 0x00000002;
    public const uint DmDisplayOrientation = 0x00000080;
    public const uint DmBitsPerPel = 0x00040000;
    public const uint DmPelsWidth = 0x00080000;
    public const uint DmPelsHeight = 0x00100000;
    public const uint DmDisplayFrequency = 0x00400000;
    public const int SwShowNormal = 1;
    public const int SmRemoteSession = 0x1000;
    public const uint ProcessSynchronize = 0x00100000;
    public const uint ProcessQueryLimitedInformation = 0x1000;
    public const uint WaitObject0 = 0;
    public const uint WaitTimeout = 0x00000102;
    public static readonly nint DpiAwarenessContextPerMonitorAwareV2 = -4;

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DisplayDevice
    {
        public int cb;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string DeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceString;
        public uint StateFlags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceID;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string DeviceKey;
        public static DisplayDevice Create() => new() { cb = Marshal.SizeOf<DisplayDevice>() };
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DevMode
    {
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmDeviceName;
        public ushort dmSpecVersion, dmDriverVersion, dmSize, dmDriverExtra;
        public uint dmFields;
        public int dmPositionX, dmPositionY;
        public uint dmDisplayOrientation, dmDisplayFixedOutput;
        public short dmColor, dmDuplex, dmYResolution, dmTTOption, dmCollate;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string dmFormName;
        public ushort dmLogPixels;
        public uint dmBitsPerPel, dmPelsWidth, dmPelsHeight, dmDisplayFlags, dmDisplayFrequency, dmICMMethod, dmICMIntent, dmMediaType, dmDitherType, dmReserved1, dmReserved2, dmPanningWidth, dmPanningHeight;
        public static DevMode Create() => new() { dmSize = (ushort)Marshal.SizeOf<DevMode>() };
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Rect { public int Left, Top, Right, Bottom; }

    [StructLayout(LayoutKind.Sequential)]
    public struct Point { public int X, Y; }

    [StructLayout(LayoutKind.Sequential)]
    public struct Placement { public int length; public uint flags, showCmd; public Point minPosition, maxPosition; public Rect normalPosition; }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct MonitorInfo { public int cbSize; public Rect monitor, work; public uint flags; [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string device; }

    [StructLayout(LayoutKind.Sequential)]
    public struct Luid { public uint LowPart; public int HighPart; }

    [StructLayout(LayoutKind.Sequential)]
    public struct DisplayConfigPathSourceInfo
    {
        public Luid adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DisplayConfigPathTargetInfo
    {
        public Luid adapterId;
        public uint id;
        public uint modeInfoIdx;
        public uint outputTechnology;
        public uint rotation;
        public uint scaling;
        public uint refreshRateNumerator;
        public uint refreshRateDenominator;
        public uint scanLineOrdering;
        public int targetAvailable;
        public uint statusFlags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DisplayConfigPathInfo
    {
        public DisplayConfigPathSourceInfo sourceInfo;
        public DisplayConfigPathTargetInfo targetInfo;
        public uint flags;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DisplayConfigModeInfo
    {
        public uint infoType;
        public uint id;
        public Luid adapterId;
        public ulong u0, u1, u2, u3, u4, u5;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct DisplayConfigDeviceInfoHeader
    {
        public uint type;
        public uint size;
        public Luid adapterId;
        public uint id;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DisplayConfigSourceDeviceName
    {
        public DisplayConfigDeviceInfoHeader header;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string viewGdiDeviceName;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct DisplayConfigTargetDeviceName
    {
        public DisplayConfigDeviceInfoHeader header;
        public uint flags;
        public uint outputTechnology;
        public ushort edidManufactureId;
        public ushort edidProductCodeId;
        public uint connectorInstance;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 64)] public string monitorFriendlyDeviceName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string monitorDevicePath;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    public struct WndClassEx
    {
        public uint cbSize;
        public uint style;
        public nint lpfnWndProc;
        public int cbClsExtra;
        public int cbWndExtra;
        public nint hInstance;
        public nint hIcon;
        public nint hCursor;
        public nint hbrBackground;
        public string? lpszMenuName;
        public string lpszClassName;
        public nint hIconSm;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct Msg
    {
        public nint hwnd;
        public uint message;
        public nint wParam;
        public nint lParam;
        public uint time;
        public Point pt;
        public uint lPrivate;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BitmapInfoHeader
    {
        public uint biSize;
        public int biWidth;
        public int biHeight;
        public ushort biPlanes;
        public ushort biBitCount;
        public uint biCompression;
        public uint biSizeImage;
        public int biXPelsPerMeter;
        public int biYPelsPerMeter;
        public uint biClrUsed;
        public uint biClrImportant;
    }

    [StructLayout(LayoutKind.Sequential)]
    public struct BitmapInfo
    {
        public BitmapInfoHeader bmiHeader;
        public uint bmiColors;
    }

    public delegate bool WindowCallback(nint hwnd, nint state);
    public delegate nint WndProcDelegate(nint hwnd, uint msg, nint wParam, nint lParam);

    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplayDevices(string? name, uint index, ref DisplayDevice device, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern bool EnumDisplaySettings(string name, int index, ref DevMode mode);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool EnumWindows(WindowCallback callback, nint state);
    [DllImport("user32.dll")] public static extern bool IsWindow(nint hwnd);
    [DllImport("user32.dll")] public static extern bool IsWindowVisible(nint hwnd);
    [DllImport("user32.dll")] public static extern bool IsIconic(nint hwnd);
    [DllImport("user32.dll")] public static extern nint GetDC(nint hwnd);
    [DllImport("user32.dll")] public static extern int ReleaseDC(nint hwnd, nint hdc);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool PrintWindow(nint hwnd, nint hdcBlt, uint nFlags);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern nint CreateCompatibleDC(nint hdc);
    [DllImport("gdi32.dll")] public static extern bool DeleteDC(nint hdc);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern nint CreateCompatibleBitmap(nint hdc, int cx, int cy);
    [DllImport("gdi32.dll")] public static extern nint SelectObject(nint hdc, nint h);
    [DllImport("gdi32.dll")] public static extern bool DeleteObject(nint ho);
    [DllImport("gdi32.dll", SetLastError = true)] public static extern int GetDIBits(nint hdc, nint hbm, uint start, uint cLines, [Out] byte[] lpvBits, ref BitmapInfo lpbmi, uint usage);
    [DllImport("user32.dll", SetLastError = true)] public static extern uint GetWindowThreadProcessId(nint hwnd, out uint pid);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool GetClientRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool GetWindowRect(nint hwnd, out Rect rect);
    [DllImport("user32.dll")] public static extern bool ClientToScreen(nint hwnd, ref Point point);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool GetWindowPlacement(nint hwnd, ref Placement placement);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPlacement(nint hwnd, ref Placement placement);
    [DllImport("user32.dll", EntryPoint = "GetWindowLongPtrW", SetLastError = true)] public static extern nint GetWindowLongPtr(nint hwnd, int index);
    [DllImport("user32.dll", EntryPoint = "SetWindowLongPtrW", SetLastError = true)] public static extern nint SetWindowLongPtr(nint hwnd, int index, nint newLong);
    [DllImport("user32.dll", CharSet = CharSet.Unicode)] public static extern int ChangeDisplaySettingsExW(string? deviceName, ref DevMode devMode, nint hwnd, uint flags, nint lParam);
    [DllImport("user32.dll")] public static extern uint GetDpiForWindow(nint hwnd);
    [DllImport("user32.dll")] public static extern uint GetDpiForSystem();
    [DllImport("user32.dll")] public static extern nint GetWindowDpiAwarenessContext(nint hwnd);
    [DllImport("user32.dll")] public static extern nint GetThreadDpiAwarenessContext();
    [DllImport("user32.dll")] public static extern int GetAwarenessFromDpiAwarenessContext(nint context);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetProcessDpiAwarenessContext(nint value);
    [DllImport("user32.dll")] public static extern bool AreDpiAwarenessContextsEqual(nint a, nint b);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool AdjustWindowRectExForDpi(ref Rect rect, uint style, bool hasMenu, uint exStyle, uint dpi);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool SetWindowPos(nint hwnd, nint hwndInsertAfter, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] public static extern nint MonitorFromWindow(nint hwnd, uint flags);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern bool GetMonitorInfo(nint monitor, ref MonitorInfo info);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern int GetClassNameW(nint hwnd, [Out] char[] className, int maxCount);
    [DllImport("user32.dll", SetLastError = true)] public static extern nint SendMessageTimeoutW(nint hwnd, uint msg, nint wParam, nint lParam, uint flags, uint timeoutMs, out nint result);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool PostMessageW(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll")] public static extern int GetSystemMetrics(int index);
    [DllImport("user32.dll")] public static extern int GetDisplayConfigBufferSizes(uint flags, out uint numPathArrayElements, out uint numModeInfoArrayElements);
    [DllImport("user32.dll")] public static extern int QueryDisplayConfig(uint flags, ref uint numPathArrayElements, [Out] DisplayConfigPathInfo[] pathArray, ref uint numModeInfoArrayElements, [Out] DisplayConfigModeInfo[] modeInfoArray, nint currentTopologyId);
    [DllImport("user32.dll")] public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigSourceDeviceName requestPacket);
    [DllImport("user32.dll")] public static extern int DisplayConfigGetDeviceInfo(ref DisplayConfigTargetDeviceName requestPacket);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern ushort RegisterClassExW(ref WndClassEx wc);
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)] public static extern nint CreateWindowExW(uint exStyle, string className, string windowName, uint style, int x, int y, int width, int height, nint parent, nint menu, nint instance, nint param);
    [DllImport("user32.dll")] public static extern bool ShowWindow(nint hwnd, int cmdShow);
    [DllImport("user32.dll")] public static extern bool UpdateWindow(nint hwnd);
    [DllImport("user32.dll")] public static extern bool DestroyWindow(nint hwnd);
    [DllImport("user32.dll")] public static extern nint DefWindowProcW(nint hwnd, uint msg, nint wParam, nint lParam);
    [DllImport("user32.dll")] public static extern void PostQuitMessage(int exitCode);
    [DllImport("user32.dll", SetLastError = true)] public static extern int GetMessageW(out Msg msg, nint hwnd, uint min, uint max);
    [DllImport("user32.dll")] public static extern bool TranslateMessage(ref Msg msg);
    [DllImport("user32.dll")] public static extern nint DispatchMessageW(ref Msg msg);
    [DllImport("user32.dll", SetLastError = true)] public static extern nuint SetTimer(nint hwnd, nuint idEvent, uint elapseMs, nint timerFunc);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool KillTimer(nint hwnd, nuint idEvent);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool RegisterHotKey(nint hwnd, int id, uint fsModifiers, uint vk);
    [DllImport("user32.dll", SetLastError = true)] public static extern bool UnregisterHotKey(nint hwnd, int id);
    [DllImport("dwmapi.dll")] public static extern int DwmGetWindowAttribute(nint hwnd, uint attribute, out Rect value, int size);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] public static extern nint GetModuleHandleW(string? moduleName);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool ProcessIdToSessionId(uint pid, out uint sessionId);
    [DllImport("kernel32.dll")] public static extern uint WTSGetActiveConsoleSessionId();
    [DllImport("kernel32.dll", SetLastError = true)] public static extern nint OpenProcess(uint desiredAccess, bool inheritHandle, uint pid);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern uint WaitForSingleObject(nint handle, uint milliseconds);
    [DllImport("kernel32.dll", SetLastError = true)] public static extern bool CloseHandle(nint handle);

    public static void EnablePerMonitorV2()
    {
        SetProcessDpiAwarenessContext(DpiAwarenessContextPerMonitorAwareV2);
    }

    public static bool IsPerMonitorV2(nint context) =>
        context != 0 && AreDpiAwarenessContextsEqual(context, DpiAwarenessContextPerMonitorAwareV2);

    public static Exception Failure(string operation) => new Win32Exception(Marshal.GetLastPInvokeError(), operation);
    public static object RectValue(Rect r) => new { left = r.Left, top = r.Top, right = r.Right, bottom = r.Bottom, width = r.Right - r.Left, height = r.Bottom - r.Top };
    public static object ModeValue(DevMode m) => new { width = m.dmPelsWidth, height = m.dmPelsHeight, refreshHz = m.dmDisplayFrequency, orientation = m.dmDisplayOrientation, bitsPerPixel = m.dmBitsPerPel, fields = m.dmFields, flags = m.dmDisplayFlags, x = m.dmPositionX, y = m.dmPositionY };
    public static int Awareness(nint context) => context == 0 ? -1 : GetAwarenessFromDpiAwarenessContext(context);

    public static nint ParseHandle(string value)
    {
        bool hex = value.StartsWith("0x", StringComparison.OrdinalIgnoreCase);
        var digits = hex ? value[2..] : value;
        if (!ulong.TryParse(digits, hex ? NumberStyles.AllowHexSpecifier : NumberStyles.None, CultureInfo.InvariantCulture, out var parsed) || parsed == 0 || parsed > long.MaxValue)
            throw new ArgumentException("Invalid HWND; provide a nonzero decimal or 0x hexadecimal handle.");
        return (nint)(long)parsed;
    }

    public static List<DisplayDevice> Sources()
    {
        var result = new List<DisplayDevice>();
        for (uint i = 0; ; i++)
        {
            var d = DisplayDevice.Create();
            if (!EnumDisplayDevices(null, i, ref d, 0)) break;
            if ((d.StateFlags & 1) != 0) result.Add(d);
        }
        return result;
    }

    public static object Monitors() => Sources().Select(d => new { device = d.DeviceName, adapter = d.DeviceString, flags = d.StateFlags, monitors = Children(d.DeviceName) }).ToArray();

    public static List<DisplayDevice> ChildDevices(string device)
    {
        var items = new List<DisplayDevice>();
        for (uint i = 0; ; i++)
        {
            var d = DisplayDevice.Create();
            if (!EnumDisplayDevices(device, i, ref d, 0)) break;
            items.Add(d);
        }
        return items;
    }

    static object[] Children(string device) =>
        ChildDevices(device).Select(d => (object)new { name = d.DeviceString, id = d.DeviceID, flags = d.StateFlags }).ToArray();

    public static object Modes(string? device)
    {
        var sources = Sources();
        if (device != null && !sources.Any(d => string.Equals(d.DeviceName, device, StringComparison.OrdinalIgnoreCase))) throw new ArgumentException("Device is not an active GDI source.");
        return sources.Where(d => device == null || string.Equals(d.DeviceName, device, StringComparison.OrdinalIgnoreCase)).Select(d =>
        {
            var current = DevMode.Create(); var registry = DevMode.Create();
            if (!EnumDisplaySettings(d.DeviceName, -1, ref current)) throw new InvalidOperationException($"Cannot read current mode for {d.DeviceName}.");
            if (!EnumDisplaySettings(d.DeviceName, -2, ref registry)) throw new InvalidOperationException($"Cannot read registry mode for {d.DeviceName}.");
            var modes = new List<object>();
            for (int i = 0; ; i++) { var mode = DevMode.Create(); if (!EnumDisplaySettings(d.DeviceName, i, ref mode)) break; modes.Add(ModeValue(mode)); }
            return new { device = d.DeviceName, current = ModeValue(current), registry = ModeValue(registry), modes };
        }).ToArray();
    }

    public static object Windows()
    {
        var items = new List<object>();
        if (!EnumWindows((h, _) => { if (IsWindowVisible(h) && GetWindowThreadProcessId(h, out uint pid) != 0) items.Add(new { hwnd = $"0x{h:X}", pid }); return true; }, 0)) throw Failure("EnumWindows failed");
        return items;
    }

    public static long WindowLong(nint hwnd, int index)
    {
        Marshal.SetLastPInvokeError(0);
        nint value = GetWindowLongPtr(hwnd, index);
        if (value == 0 && Marshal.GetLastPInvokeError() != 0) throw Failure("GetWindowLongPtr failed");
        return value.ToInt64();
    }

    public static long SetWindowLongPtrChecked(nint hwnd, int index, long value)
    {
        Marshal.SetLastPInvokeError(0);
        nint prev = SetWindowLongPtr(hwnd, index, (nint)value);
        if (prev == 0 && Marshal.GetLastPInvokeError() != 0) throw Failure("SetWindowLongPtrW failed");
        return prev.ToInt64();
    }

    public static string GetWindowClassName(nint hwnd)
    {
        var buf = new char[256];
        int len = GetClassNameW(hwnd, buf, buf.Length);
        if (len <= 0) throw Failure("GetClassNameW failed");
        return new string(buf, 0, len);
    }

    public static Rect GetClientScreenRect(nint hwnd, Rect client)
    {
        var tl = new Point { X = client.Left, Y = client.Top };
        var br = new Point { X = client.Right, Y = client.Bottom };
        if (!ClientToScreen(hwnd, ref tl) || !ClientToScreen(hwnd, ref br))
            throw new InvalidOperationException("ClientToScreen failed.");
        return new Rect { Left = tl.X, Top = tl.Y, Right = br.X, Bottom = br.Y };
    }

    public static Rect? TryGetExtendedFrameBounds(nint hwnd)
    {
        int hr = DwmGetWindowAttribute(hwnd, DwmwaExtendedFrameBounds, out var rect, Marshal.SizeOf<Rect>());
        return hr == 0 ? rect : null;
    }

    public static string? TryGetProcessStartTimeUtc(uint pid)
    {
        try
        {
            using var process = Process.GetProcessById(checked((int)pid));
            return process.StartTime.ToUniversalTime().ToString("O");
        }
        catch (Exception ex) when (ex is ArgumentException or InvalidOperationException or Win32Exception)
        {
            return null;
        }
    }

    public static object Inspect(nint hwnd)
    {
        if (!IsWindow(hwnd)) throw new ArgumentException("HWND does not exist.");
        if (GetWindowThreadProcessId(hwnd, out uint pid) == 0) throw Failure("GetWindowThreadProcessId failed");
        if (!GetClientRect(hwnd, out var client)) throw Failure("GetClientRect failed");
        if (!GetWindowRect(hwnd, out var outer)) throw Failure("GetWindowRect failed");
        var clientScreen = GetClientScreenRect(hwnd, client);
        var extendedFrame = TryGetExtendedFrameBounds(hwnd);
        var placement = new Placement { length = Marshal.SizeOf<Placement>() };
        if (!GetWindowPlacement(hwnd, ref placement)) throw Failure("GetWindowPlacement failed");
        var monitor = MonitorFromWindow(hwnd, 2);
        if (monitor == 0) throw new InvalidOperationException("MonitorFromWindow returned null.");
        var info = new MonitorInfo { cbSize = Marshal.SizeOf<MonitorInfo>() };
        if (!GetMonitorInfo(monitor, ref info)) throw Failure("GetMonitorInfo failed");
        var style = WindowLong(hwnd, -16); var exStyle = WindowLong(hwnd, -20);
        uint dpi = GetDpiForWindow(hwnd);
        if (dpi == 0) throw new InvalidOperationException("GetDpiForWindow failed; HWND may have closed.");
        string? startTime = TryGetProcessStartTimeUtc(pid);
        string className = GetWindowClassName(hwnd);
        var callerCtx = GetThreadDpiAwarenessContext();
        return new
        {
            hwnd = $"0x{hwnd:X}",
            className,
            pid,
            processStartTimeUtc = startTime,
            device = info.device,
            client = RectValue(client),
            clientScreen = RectValue(clientScreen),
            outer = RectValue(outer),
            extendedFrame = extendedFrame is Rect ef ? RectValue(ef) : null,
            style,
            exStyle,
            placement = new
            {
                placement.flags,
                placement.showCmd,
                minPosition = new { placement.minPosition.X, placement.minPosition.Y },
                maxPosition = new { placement.maxPosition.X, placement.maxPosition.Y },
                normalPosition = RectValue(placement.normalPosition)
            },
            dpi,
            targetDpiAwareness = Awareness(GetWindowDpiAwarenessContext(hwnd)),
            callerDpiAwareness = Awareness(callerCtx),
            isPerMonitorV2 = IsPerMonitorV2(callerCtx),
            coordinateNote = "Screen/clientScreen/outer/extendedFrame use physical pixels under PerMonitorV2; placement.normalPosition uses workspace coordinates."
        };
    }
}
