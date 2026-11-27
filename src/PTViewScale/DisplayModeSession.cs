using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Text;
using System.Text.Json;

static class DisplayModeSession
{
    internal const string ChildArgument = "--display-watchdog";
    internal const int ConfirmTimeoutSeconds = 15;
#if VIEWPORT_FIXTURE
    const string SessionLock = @"Local\PTViewScale.DisplayWatchdog.Fixture";
#else
    const string SessionLock = @"Local\PTViewScale.DisplayWatchdog";
#endif
    const uint FixedOutputField = 0x20000000;
    const uint DmPositionField = 0x00000020;
    const uint DisplayDeviceActive = 0x00000001;
    const uint DisplayDevicePrimary = 0x00000004;

    internal sealed record ResolutionOption(int Width, int Height, string AspectLabel, bool Recommended, int[] RefreshRatesHz);
    internal sealed record DisplayMonitorInfo(
        string DeviceName,
        string FriendlyName,
        bool IsPrimary,
        int CurrentWidth,
        int CurrentHeight,
        int CurrentHz,
        int PositionX,
        int PositionY,
        string MonitorDeviceId,
        string MonitorDevicePath,
        uint CcdSourceId,
        uint CcdTargetId,
        uint AdapterIdLow,
        int AdapterIdHigh,
        ResolutionOption[] Modes);
    internal sealed record DisplayScanResult(bool Ok, string? Error, int ActiveMonitorCount, DisplayMonitorInfo[] Monitors);
    internal sealed record Reply(bool Active, bool Confirmed, string? Error = null);

    sealed record CcdPathEntry(
        string ViewGdiDeviceName,
        string FriendlyName,
        string MonitorDevicePath,
        uint SourceId,
        uint TargetId,
        uint AdapterIdLow,
        int AdapterIdHigh);

    sealed record TargetPreflight(
        uint SessionId,
        int ActiveGdiSourceCount,
        int CcdActivePathCount,
        string DeviceName,
        string MonitorDeviceId,
        string MonitorDevicePath,
        uint CcdSourceId,
        uint CcdTargetId,
        uint AdapterIdLow,
        int AdapterIdHigh);

    static Native.DevMode Current(string device)
    {
        var mode = Native.DevMode.Create();
        if (!Native.EnumDisplaySettings(device, -1, ref mode)) throw new InvalidOperationException("Không đọc được cấu hình màn hình hiện tại.");
        return mode;
    }

    static List<Native.DevMode> Modes(string device)
    {
        var modes = new List<Native.DevMode>();
        for (int i = 0; ; i++)
        {
            var mode = Native.DevMode.Create();
            if (!Native.EnumDisplaySettings(device, i, ref mode)) break;
            if (mode.dmDisplayOrientation != 0 || mode.dmBitsPerPel != 32 || mode.dmPelsWidth < mode.dmPelsHeight || mode.dmDisplayFrequency <= 1) continue;
            mode.dmDriverExtra = 0;
            var test = mode;
            if (Native.ChangeDisplaySettingsExW(device, ref test, 0, Native.CdsTest, 0) == 0) modes.Add(mode);
        }
        return modes;
    }

    static string Aspect(int width, int height)
    {
        int a = width, b = height;
        while (b != 0) (a, b) = (b, a % b);
        return $"{width / a}:{height / a}";
    }

    static uint VerifyConsoleSession()
    {
        if (Native.GetSystemMetrics(Native.SmRemoteSession) != 0)
            throw new InvalidOperationException("Không hỗ trợ đổi chế độ màn hình qua phiên điều khiển từ xa.");
        if (!Native.ProcessIdToSessionId((uint)Environment.ProcessId, out uint sessionId))
            throw Native.Failure("ProcessIdToSessionId failed");
        uint activeConsoleSession = Native.WTSGetActiveConsoleSessionId();
        if (sessionId != activeConsoleSession)
            throw new InvalidOperationException($"Phiên làm việc không khớp console đang hoạt động ({sessionId} != {activeConsoleSession}).");
        return sessionId;
    }

    static (int ActivePathCount, List<CcdPathEntry> Entries) QueryCcdEntries()
    {
        uint flags = Native.QdcOnlyActivePaths | Native.QdcVirtualModeAware;
        Native.DisplayConfigPathInfo[]? paths = null;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            int sizeRc = Native.GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount);
            if (sizeRc != Native.ErrorSuccess)
                throw new InvalidOperationException($"GetDisplayConfigBufferSizes failed with {sizeRc}.");
            var p = new Native.DisplayConfigPathInfo[pathCount];
            var m = new Native.DisplayConfigModeInfo[modeCount];
            int queryRc = Native.QueryDisplayConfig(flags, ref pathCount, p, ref modeCount, m, 0);
            if (queryRc == Native.ErrorSuccess)
            {
                paths = p[..(int)pathCount];
                break;
            }
            if (queryRc != Native.ErrorInsufficientBuffer)
                throw new InvalidOperationException($"QueryDisplayConfig failed with {queryRc}.");
        }
        if (paths == null)
            throw new InvalidOperationException("QueryDisplayConfig exceeded retry limit due to topology changes.");

        var entries = new List<CcdPathEntry>(paths.Length);
        foreach (var path in paths)
        {
            var srcName = new Native.DisplayConfigSourceDeviceName
            {
                header = new Native.DisplayConfigDeviceInfoHeader
                {
                    type = 1,
                    size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.DisplayConfigSourceDeviceName>(),
                    adapterId = path.sourceInfo.adapterId,
                    id = path.sourceInfo.id
                }
            };
            if (Native.DisplayConfigGetDeviceInfo(ref srcName) != Native.ErrorSuccess) continue;

            var tgtName = new Native.DisplayConfigTargetDeviceName
            {
                header = new Native.DisplayConfigDeviceInfoHeader
                {
                    type = 2,
                    size = (uint)System.Runtime.InteropServices.Marshal.SizeOf<Native.DisplayConfigTargetDeviceName>(),
                    adapterId = path.targetInfo.adapterId,
                    id = path.targetInfo.id
                }
            };
            if (Native.DisplayConfigGetDeviceInfo(ref tgtName) != Native.ErrorSuccess) continue;

            entries.Add(new CcdPathEntry(
                srcName.viewGdiDeviceName,
                tgtName.monitorFriendlyDeviceName,
                tgtName.monitorDevicePath,
                path.sourceInfo.id,
                path.targetInfo.id,
                path.sourceInfo.adapterId.LowPart,
                path.sourceInfo.adapterId.HighPart));
        }
        return (paths.Length, entries);
    }

    internal static DisplayScanResult ScanAllDisplays()
    {
        int count = System.Windows.Forms.Screen.AllScreens.Length;
        try
        {
            _ = VerifyConsoleSession();
            var sources = Native.Sources();
            if (sources.Count == 0)
                throw new InvalidOperationException("Không tìm thấy màn hình đang hoạt động.");

            var (ccdActivePathCount, ccdEntries) = QueryCcdEntries();
            var monitors = new List<DisplayMonitorInfo>();

            foreach (var source in sources)
            {
                var current = Current(source.DeviceName);
                if (current.dmDisplayOrientation != 0 || current.dmPelsWidth < current.dmPelsHeight) continue;

                var attachedMonitors = Native.ChildDevices(source.DeviceName)
                    .Where(m => (m.StateFlags & DisplayDeviceActive) != 0)
                    .ToList();
                var ccdMatches = ccdEntries
                    .Where(e => string.Equals(e.ViewGdiDeviceName, source.DeviceName, StringComparison.OrdinalIgnoreCase))
                    .ToList();
                if (attachedMonitors.Count != 1 || ccdMatches.Count != 1) continue;

                var options = Modes(source.DeviceName).GroupBy(m => (m.dmPelsWidth, m.dmPelsHeight)).Select(g =>
                {
                    int w = checked((int)g.Key.dmPelsWidth), h = checked((int)g.Key.dmPelsHeight);
                    string aspect = Aspect(w, h);
                    bool recommended = aspect is "4:3" or "5:4" or "8:5" && (w != current.dmPelsWidth || h != current.dmPelsHeight);
                    return new ResolutionOption(w, h, aspect == "8:5" ? "16:10" : aspect, recommended, g.Select(m => (int)m.dmDisplayFrequency).Distinct().OrderDescending().ToArray());
                }).OrderByDescending(o => o.Recommended).ThenByDescending(o => o.Width).ThenByDescending(o => o.Height).ToArray();
                if (options.Length == 0) continue;

                var ccd = ccdMatches[0];
                string friendly = !string.IsNullOrWhiteSpace(ccd.FriendlyName) ? ccd.FriendlyName
                    : !string.IsNullOrWhiteSpace(attachedMonitors[0].DeviceString) ? attachedMonitors[0].DeviceString
                    : !string.IsNullOrWhiteSpace(source.DeviceString) ? source.DeviceString
                    : source.DeviceName;

                monitors.Add(new DisplayMonitorInfo(
                    source.DeviceName,
                    friendly,
                    (source.StateFlags & DisplayDevicePrimary) != 0,
                    (int)current.dmPelsWidth,
                    (int)current.dmPelsHeight,
                    (int)current.dmDisplayFrequency,
                    current.dmPositionX,
                    current.dmPositionY,
                    attachedMonitors[0].DeviceID,
                    ccd.MonitorDevicePath,
                    ccd.SourceId,
                    ccd.TargetId,
                    ccd.AdapterIdLow,
                    ccd.AdapterIdHigh,
                    options));
            }

            if (monitors.Count == 0)
                throw new InvalidOperationException("Không tìm thấy màn hình ngang (0°) có chế độ hợp lệ.");

            var ordered = monitors
                .OrderByDescending(m => m.IsPrimary)
                .ThenBy(m => m.DeviceName, StringComparer.OrdinalIgnoreCase)
                .ToArray();
            return new(true, null, Math.Max(ccdActivePathCount, ordered.Length), ordered);
        }
        catch (Exception ex)
        {
            return new(false, $"Không thể quét màn hình: {ex.Message}", count, []);
        }
    }

    static TargetPreflight CaptureTargetPreflight(string? targetDeviceName)
    {
        var callerCtx = Native.GetThreadDpiAwarenessContext();
        if (!Native.IsPerMonitorV2(callerCtx))
            throw new InvalidOperationException($"Yêu cầu PerMonitorV2 DPI awareness trước khi đổi màn hình (awareness={Native.Awareness(callerCtx)}).");

        uint sessionId = VerifyConsoleSession();
        var sources = Native.Sources();
        if (sources.Count == 0)
            throw new InvalidOperationException("Không tìm thấy màn hình đang hoạt động.");

        Native.DisplayDevice source;
        if (string.IsNullOrWhiteSpace(targetDeviceName))
        {
            source = sources.FirstOrDefault(s => (s.StateFlags & DisplayDevicePrimary) != 0);
            if (string.IsNullOrEmpty(source.DeviceName)) source = sources[0];
        }
        else
        {
            source = sources.FirstOrDefault(s => string.Equals(s.DeviceName, targetDeviceName, StringComparison.OrdinalIgnoreCase));
            if (string.IsNullOrEmpty(source.DeviceName))
                throw new InvalidOperationException($"Màn hình mục tiêu '{targetDeviceName}' không còn hoạt động.");
        }

        var attachedMonitors = Native.ChildDevices(source.DeviceName)
            .Where(m => (m.StateFlags & DisplayDeviceActive) != 0)
            .ToList();
        if (attachedMonitors.Count != 1)
            throw new InvalidOperationException($"Màn hình '{source.DeviceName}' có {attachedMonitors.Count} thiết bị gắn kèm; từ chối áp dụng.");

        var current = Current(source.DeviceName);
        if (current.dmDisplayOrientation != 0 || current.dmPelsWidth < current.dmPelsHeight)
            throw new InvalidOperationException($"Màn hình '{source.DeviceName}' phải ở chế độ ngang 0° (hiện tại {current.dmPelsWidth}×{current.dmPelsHeight}, orientation={current.dmDisplayOrientation}).");

        var (ccdActivePathCount, ccdEntries) = QueryCcdEntries();
        var ccdMatches = ccdEntries
            .Where(e => string.Equals(e.ViewGdiDeviceName, source.DeviceName, StringComparison.OrdinalIgnoreCase))
            .ToList();
        if (ccdMatches.Count != 1)
            throw new InvalidOperationException($"Không xác định được đường dẫn CCD duy nhất cho '{source.DeviceName}' ({ccdMatches.Count} đường dẫn).");

        var ccd = ccdMatches[0];
        return new TargetPreflight(
            sessionId,
            sources.Count,
            ccdActivePathCount,
            source.DeviceName,
            attachedMonitors[0].DeviceID,
            ccd.MonitorDevicePath,
            ccd.SourceId,
            ccd.TargetId,
            ccd.AdapterIdLow,
            ccd.AdapterIdHigh);
    }

    internal static Process StartChild()
    {
        var start = new ProcessStartInfo(Environment.ProcessPath!) { UseShellExecute = false, RedirectStandardInput = true, RedirectStandardOutput = true, StandardOutputEncoding = Encoding.UTF8, CreateNoWindow = true };
        if (Path.GetFileName(start.FileName).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase)) start.ArgumentList.Add(Assembly.GetEntryAssembly()!.Location);
        start.ArgumentList.Add(ChildArgument);
        return Process.Start(start) ?? throw new InvalidOperationException("Không khởi động được tiến trình khôi phục màn hình.");
    }

    internal static async Task<Reply> Request(Process child, string command)
    {
        await child.StandardInput.WriteLineAsync(command);
        await child.StandardInput.FlushAsync();
        string line = await child.StandardOutput.ReadLineAsync() ?? throw new IOException("Tiến trình khôi phục màn hình đã dừng.");
        return JsonSerializer.Deserialize<Reply>(line) ?? throw new IOException("Phản hồi khôi phục không hợp lệ.");
    }

    static void Send(Reply reply) { Console.WriteLine(JsonSerializer.Serialize(reply)); Console.Out.Flush(); }

    static bool SameDisplay(TargetPreflight a, TargetPreflight b) =>
        a.SessionId == b.SessionId &&
        a.ActiveGdiSourceCount == b.ActiveGdiSourceCount &&
        a.CcdActivePathCount == b.CcdActivePathCount &&
        string.Equals(a.DeviceName, b.DeviceName, StringComparison.OrdinalIgnoreCase) &&
        a.MonitorDeviceId == b.MonitorDeviceId &&
        a.MonitorDevicePath == b.MonitorDevicePath &&
        a.CcdSourceId == b.CcdSourceId &&
        a.CcdTargetId == b.CcdTargetId &&
        a.AdapterIdLow == b.AdapterIdLow &&
        a.AdapterIdHigh == b.AdapterIdHigh;

    internal static int RunChild()
    {
        if (!Console.IsInputRedirected || !Console.IsOutputRedirected) return 2;
        Console.OutputEncoding = Encoding.UTF8;
        using var mutex = new Mutex(true, SessionLock, out bool acquired);
        if (!acquired) { Send(new(false, false, "Một phiên màn hình khác đang chạy.")); return 1; }
        Native.DevMode original = default;
        TargetPreflight? environment = null;
        bool dirty = false, confirmed = false;
        try
        {
            string[] parts = (Console.ReadLine() ?? "").Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 4 || parts[0] != "apply" || !int.TryParse(parts[1], out int width) || !int.TryParse(parts[2], out int height) || !int.TryParse(parts[3], out int hz) || width <= 0 || height <= 0 || hz <= 1)
                throw new InvalidOperationException("Lệnh áp dụng không hợp lệ.");
            string? targetDeviceName = parts.Length >= 5 ? string.Join(' ', parts[4..]) : null;
            environment = CaptureTargetPreflight(targetDeviceName);
            original = Current(environment.DeviceName);
            original.dmDriverExtra = 0;
            var matches = Modes(environment.DeviceName).Where(m => m.dmPelsWidth == width && m.dmPelsHeight == height && m.dmDisplayFrequency == hz).OrderByDescending(m => (m.dmFields & FixedOutputField) != 0 && m.dmDisplayFixedOutput == 1).ToArray();
            if (matches.Length == 0) throw new InvalidOperationException("Chế độ được chọn không được màn hình hỗ trợ.");
            if (!SameDisplay(environment, CaptureTargetPreflight(environment.DeviceName))) throw new InvalidOperationException("Màn hình đã thay đổi; từ chối áp dụng.");
            var target = matches[0];
            dirty = true;
            int result = Native.ChangeDisplaySettingsExW(environment.DeviceName, ref target, 0, 0, 0);
            if (result != 0) throw new InvalidOperationException($"Không thể áp dụng chế độ màn hình (mã {result}).");
            Send(new(true, false));
            var deadline = Stopwatch.StartNew();
            Task<string?>? pendingRead = null;
            while (true)
            {
                pendingRead ??= Task.Run(Console.ReadLine);
                if (!confirmed)
                {
                    var remaining = TimeSpan.FromSeconds(ConfirmTimeoutSeconds) - deadline.Elapsed;
                    if (remaining < TimeSpan.Zero) remaining = TimeSpan.Zero;
                    if (Task.WhenAny(pendingRead, Task.Delay(remaining)).GetAwaiter().GetResult() != pendingRead)
                    {
                        string? failure = Restore(environment, ref original);
                        dirty = failure != null;
                        if (failure != null)
                        {
                            Send(new(true, confirmed, failure));
                            return 1;
                        }
                        Send(new(false, false, "Hết thời gian xác nhận 15 giây; đã tự động khôi phục màn hình gốc."));
                        return 0;
                    }
                }
                string? command = pendingRead.GetAwaiter().GetResult();
                pendingRead = null;
                if (command == null) break;
                if (command == "confirm") { confirmed = true; Send(new(true, true)); }
                else if (command == "restore")
                {
                    string? failure = Restore(environment, ref original);
                    dirty = failure != null;
                    if (failure != null)
                    {
                        Send(new(true, confirmed, failure));
                        continue;
                    }
                    Send(new(false, false, null));
                    return 0;
                }
                else Send(new(true, confirmed, "Lệnh không hợp lệ."));
            }
            return 0;
        }
        catch (Exception ex)
        {
            if (dirty && environment != null) { string? failure = Restore(environment, ref original); dirty = failure != null; Send(new(dirty, false, $"{ex.Message} {failure}".Trim())); }
            else Send(new(false, false, ex.Message));
            return 1;
        }
        finally
        {
            if (dirty && environment != null) _ = Restore(environment, ref original);
            mutex.ReleaseMutex();
        }
    }

    static string? Restore(TargetPreflight environment, ref Native.DevMode original)
    {
        try
        {
            if (!SameDisplay(environment, CaptureTargetPreflight(environment.DeviceName)))
                return "Màn hình hoặc bố cục đa màn hình đã thay đổi; không thể khôi phục tự động an toàn.";
            var restore = original;
            restore.dmFields |= DmPositionField;
            int result = Native.ChangeDisplaySettingsExW(environment.DeviceName, ref restore, 0, 0, 0);
            if (result != 0) return $"Khôi phục màn hình thất bại (mã {result}).";
            var actual = Current(environment.DeviceName);
            return actual.dmPelsWidth == original.dmPelsWidth && actual.dmPelsHeight == original.dmPelsHeight && actual.dmDisplayFrequency == original.dmDisplayFrequency && actual.dmDisplayOrientation == original.dmDisplayOrientation && actual.dmPositionX == original.dmPositionX && actual.dmPositionY == original.dmPositionY ? null : "Không xác minh được cấu hình màn hình gốc.";
        }
        catch (Exception ex) { return $"Khôi phục màn hình thất bại: {ex.Message}"; }
    }
}
