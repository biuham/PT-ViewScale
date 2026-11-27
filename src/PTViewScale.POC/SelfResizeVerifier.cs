using System.Diagnostics;
using System.Globalization;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;

static class SelfResizeVerifier
{
    public const string FixtureClassName = "PTViewScale.POC.Fixture";
    static readonly JsonSerializerOptions JsonOpts = new() { WriteIndented = true };
    static Native.WndProcDelegate? _wndProcKeepAlive;

    public sealed record RectDto(int Left, int Top, int Right, int Bottom, int Width, int Height)
    {
        public static RectDto From(Native.Rect r) => new(r.Left, r.Top, r.Right, r.Bottom, r.Right - r.Left, r.Bottom - r.Top);
        public Native.Rect ToNative() => new() { Left = Left, Top = Top, Right = Right, Bottom = Bottom };
    }

    public sealed record PointDto(int X, int Y)
    {
        public static PointDto From(Native.Point p) => new(p.X, p.Y);
        public Native.Point ToNative() => new() { X = X, Y = Y };
    }

    public sealed record PlacementDto(uint Flags, uint ShowCmd, PointDto MinPosition, PointDto MaxPosition, RectDto NormalPosition)
    {
        public static PlacementDto From(Native.Placement p) =>
            new(p.flags, p.showCmd, PointDto.From(p.minPosition), PointDto.From(p.maxPosition), RectDto.From(p.normalPosition));

        public Native.Placement ToNative() => new()
        {
            length = Marshal.SizeOf<Native.Placement>(),
            flags = Flags,
            showCmd = ShowCmd,
            minPosition = MinPosition.ToNative(),
            maxPosition = MaxPosition.ToNative(),
            normalPosition = NormalPosition.ToNative()
        };
    }

    public sealed record ModeDto(uint Width, uint Height, uint RefreshHz, uint Orientation, uint BitsPerPixel, uint Fields, uint Flags, int X, int Y)
    {
        public static ModeDto From(Native.DevMode m) =>
            new(m.dmPelsWidth, m.dmPelsHeight, m.dmDisplayFrequency, m.dmDisplayOrientation, m.dmBitsPerPel, m.dmFields, m.dmDisplayFlags, m.dmPositionX, m.dmPositionY);
    }

    public sealed record EnvironmentPreflight(
        uint SessionId,
        uint ActiveConsoleSessionId,
        bool IsRemoteSession,
        bool IsPerMonitorV2,
        int CallerDpiAwareness,
        int ActiveGdiSourceCount,
        int AttachedMonitorCount,
        string AdapterDeviceName,
        string AdapterString,
        string MonitorDeviceId,
        string MonitorFriendlyName,
        string MonitorDevicePath,
        int CcdActivePathCount,
        uint CcdSourceId,
        uint CcdTargetId,
        uint AdapterIdLow,
        int AdapterIdHigh,
        ModeDto CurrentMode);

    public sealed record WindowSnapshot(
        string Hwnd,
        string ClassName,
        uint Pid,
        string ProcessStartTimeUtc,
        string MonitorDevice,
        uint Dpi,
        int CallerDpiAwareness,
        int TargetDpiAwareness,
        long Style,
        long ExStyle,
        PlacementDto Placement,
        RectDto Client,
        RectDto ClientScreen,
        RectDto Outer,
        RectDto ExtendedFrame,
        bool CoordinateSystemConsistent);

    public sealed record ProcessIdentity(uint Pid, string ProcessStartTimeUtc);

    public sealed record DurableSnapshot(
        int SchemaVersion,
        string CreatedUtc,
        string Scenario,
        int TimeoutMs,
        EnvironmentPreflight Environment,
        WindowSnapshot WindowA1,
        ProcessIdentity Coordinator,
        int TargetClientWidth,
        int TargetClientHeight);

    public sealed record WatchdogResult(
        string Status,
        string TriggerReason,
        string TimestampUtc,
        bool FixtureAliveBeforeRestore,
        bool FixtureAliveAfterRestore,
        WindowSnapshot? WindowA2,
        ModeDto? DisplayModeA2,
        List<string> Diffs,
        string? Error);

    public sealed record FixtureInfo(string Hwnd, uint Pid, string ProcessStartTimeUtc);

    public sealed record CrashMeta(
        FixtureInfo Fixture,
        int WatchdogPid,
        string SnapshotPath,
        string ReadyFile,
        string ResultFile,
        string DisarmFile,
        string BFile);

    internal const long StripBorderlessStyle = Native.WsCaption | Native.WsThickFrame | Native.WsMinimizeBox | Native.WsMaximizeBox | Native.WsSysMenu;
    internal const long StripBorderlessExStyle = Native.WsExDlgModalFrame | Native.WsExClientEdge | Native.WsExStaticEdge | Native.WsExWindowEdge;

    public static object RunVerify(string[] args, bool borderless = false)
    {
        string scenario = "all";
        int targetWidth = borderless ? 1280 : 960;
        int targetHeight = 720;
        int timeoutMs = 1500;
        string? artifactDir = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scenario" when i + 1 < args.Length:
                    scenario = args[++i].ToLowerInvariant();
                    break;
                case "--width" when i + 1 < args.Length && int.TryParse(args[++i], out int w) && w >= 200:
                    targetWidth = w;
                    break;
                case "--height" when i + 1 < args.Length && int.TryParse(args[++i], out int h) && h >= 200:
                    targetHeight = h;
                    break;
                case "--timeout-ms" when i + 1 < args.Length && int.TryParse(args[++i], out int t) && t >= 200:
                    timeoutMs = t;
                    break;
                case "--artifact-dir" when i + 1 < args.Length:
                    artifactDir = args[++i];
                    break;
                default:
                    throw new ArgumentException($"Unknown or incomplete argument: {args[i]}");
            }
        }

        if (scenario is not ("normal" or "timeout" or "crash" or "mismatch" or "all"))
            throw new ArgumentException("Invalid --scenario; expected normal | timeout | crash | mismatch | all.");

        string tag = borderless ? "poc-hydro-002-borderless" : "poc-terra-002";
        artifactDir ??= Path.Combine(Directory.GetCurrentDirectory(), ".scratch", $"{tag}-{DateTime.UtcNow:yyyyMMdd-HHmmss}");
        Directory.CreateDirectory(artifactDir);

        var preflight = CaptureAndValidatePreflight();
        var results = new Dictionary<string, object>();

        if (scenario is "normal" or "all")
            results["normal"] = ExecuteNormalOrTimeoutScenario("normal", targetWidth, targetHeight, timeoutMs, artifactDir, borderless);
        if (scenario is "timeout" or "all")
            results["timeout"] = ExecuteNormalOrTimeoutScenario("timeout", targetWidth, targetHeight, timeoutMs, artifactDir, borderless);
        if (scenario is "crash" or "all")
            results["crash"] = ExecuteCrashScenario(targetWidth, targetHeight, timeoutMs, artifactDir, borderless);
        if (scenario is "mismatch" or "all")
            results["mismatch"] = ExecuteMismatchRefusalScenario(targetWidth, targetHeight, artifactDir, borderless);

        bool allPassed = results.Values.All(r =>
        {
            var json = JsonSerializer.SerializeToElement(r);
            return json.TryGetProperty("status", out var st) && st.GetString() == "PASS";
        });

        var summary = new
        {
            status = allPassed ? "PASS" : "FAIL",
            mode = borderless ? "borderless-same-client" : "client-resize",
            artifactDir,
            preflight,
            targetClient = new { width = targetWidth, height = targetHeight },
            scenarios = results
        };
        WriteJsonAtomic(Path.Combine(artifactDir, "summary.json"), summary);
        return summary;
    }

    static object ExecuteNormalOrTimeoutScenario(string mode, int targetWidth, int targetHeight, int timeoutMs, string artifactDir, bool borderless)
    {
        string prefix = Path.Combine(artifactDir, mode);
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";

        using var fixture = SpawnFixture(1280, 720, 120, 120, 120000);
        Process? watchdog = null;
        try
        {
            var env = CaptureAndValidatePreflight();
            var a1 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            var coordId = new ProcessIdentity((uint)Environment.ProcessId, Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));
            var snapshot = new DurableSnapshot(1, DateTime.UtcNow.ToString("O"), mode, timeoutMs, env, a1, coordId, targetWidth, targetHeight);
            WriteJsonAtomic(snapshotPath, snapshot);

            watchdog = SpawnWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
            WaitForWatchdogReady(watchdog, readyFile, 10000);

            ApplyTargetMutation(fixture.Hwnd, a1, targetWidth, targetHeight, borderless);
            var b = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            var modeB = ReadCurrentMode(env.AdapterDeviceName);

            bool targetApplied = VerifyTargetState(a1, b, env.CurrentMode, modeB, targetWidth, targetHeight, borderless);

            WatchdogResult? wdResult;
            WindowSnapshot a2;
            ModeDto modeA2;
            List<string> diffs;

            if (mode == "normal")
            {
                var refusal = VerifyIdentityAndTopology(snapshot);
                if (refusal != null) throw new InvalidOperationException($"Pre-restore verification failed: {refusal}");

                RestoreFromSnapshot(fixture.Hwnd, a1);
                a2 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
                modeA2 = ReadCurrentMode(env.AdapterDeviceName);
                diffs = CompareSnapshots(a1, a2, env.CurrentMode, modeA2);

                File.WriteAllText(disarmFile, DateTime.UtcNow.ToString("O"));
                if (!watchdog.WaitForExit(5000))
                {
                    watchdog.Kill();
                    throw new TimeoutException("Watchdog did not exit after disarm.");
                }
                wdResult = ReadJson<WatchdogResult>(resultFile);
            }
            else
            {
                if (!watchdog.WaitForExit(timeoutMs + 8000))
                {
                    watchdog.Kill();
                    throw new TimeoutException("Watchdog did not complete timeout restore in time.");
                }
                wdResult = ReadJson<WatchdogResult>(resultFile);
                if (!Native.IsWindow(fixture.Hwnd))
                    throw new InvalidOperationException("Fixture closed prematurely; closing window is not restore.");
                a2 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
                modeA2 = ReadCurrentMode(env.AdapterDeviceName);
                diffs = CompareSnapshots(a1, a2, env.CurrentMode, modeA2);
            }

            bool fixtureStillAlive = Native.IsWindow(fixture.Hwnd);
            bool passed = targetApplied && fixtureStillAlive && diffs.Count == 0 &&
                          (mode == "normal" ? wdResult?.Status == "DISARMED" : wdResult?.Status == "RESTORED");

            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = mode,
                borderless,
                targetApplied,
                fixtureStillAliveAtA2 = fixtureStillAlive,
                snapshotPath,
                resultFile,
                a1,
                b,
                modeB,
                a2,
                modeA2,
                diffs,
                watchdog = wdResult
            };
            WriteJsonAtomic($"{prefix}-report.json", report);
            return report;
        }
        finally
        {
            CleanupProcess(watchdog);
            fixture.CloseCleanly();
        }
    }

    static object ExecuteCrashScenario(int targetWidth, int targetHeight, int timeoutMs, string artifactDir, bool borderless)
    {
        string prefix = Path.Combine(artifactDir, "crash");
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";
        string bFile = $"{prefix}-b.json";
        string metaFile = $"{prefix}-meta.json";

        var coordArgs = new List<string>
        {
            "--internal-crash-coordinator",
            "--snapshot", snapshotPath,
            "--ready-file", readyFile,
            "--result-file", resultFile,
            "--disarm-file", disarmFile,
            "--b-file", bFile,
            "--meta-file", metaFile,
            "--width", targetWidth.ToString(CultureInfo.InvariantCulture),
            "--height", targetHeight.ToString(CultureInfo.InvariantCulture),
            "--timeout-ms", timeoutMs.ToString(CultureInfo.InvariantCulture)
        };
        if (borderless) coordArgs.Add("--borderless");

        var coordProc = StartSelfProcess(coordArgs.ToArray());

        nint fixtureHwnd = 0;
        uint fixturePid = 0;
        Process? watchdogProc = null;
        try
        {
            if (!coordProc.WaitForExit(15000))
            {
                coordProc.Kill();
                throw new TimeoutException("Crash coordinator did not terminate as expected.");
            }
            int coordExitCode = coordProc.ExitCode;
            if (coordExitCode == 0)
                throw new InvalidOperationException("Crash coordinator exited with 0 instead of abnormal termination.");

            var meta = ReadJson<CrashMeta>(metaFile) ?? throw new InvalidOperationException("Missing crash-meta.json.");
            fixtureHwnd = Native.ParseHandle(meta.Fixture.Hwnd);
            fixturePid = meta.Fixture.Pid;

            try
            {
                watchdogProc = Process.GetProcessById(meta.WatchdogPid);
                if (!watchdogProc.WaitForExit(10000))
                {
                    watchdogProc.Kill();
                    throw new TimeoutException("Watchdog did not finish restore after coordinator crash.");
                }
            }
            catch (ArgumentException)
            {
                // Watchdog already exited before GetProcessById; wait briefly for atomic resultFile if still flushing.
                var sw = Stopwatch.StartNew();
                while (!File.Exists(resultFile) && sw.ElapsedMilliseconds < 3000) Thread.Sleep(20);
            }

            var wdResult = ReadJson<WatchdogResult>(resultFile) ?? throw new InvalidOperationException("Missing watchdog result file.");
            var snapshot = ReadJson<DurableSnapshot>(snapshotPath) ?? throw new InvalidOperationException("Missing snapshot file.");
            var bState = ReadJson<WindowSnapshot>(bFile) ?? throw new InvalidOperationException("Missing B state file.");

            bool fixtureStillAlive = Native.IsWindow(fixtureHwnd);
            if (!fixtureStillAlive)
                throw new InvalidOperationException("Fixture died when coordinator crashed; closing window is not restore.");

            var env = CaptureAndValidatePreflight();
            var a2 = CaptureWindowSnapshot(fixtureHwnd, fixturePid, meta.Fixture.ProcessStartTimeUtc, env);
            var modeA2 = ReadCurrentMode(env.AdapterDeviceName);
            var diffs = CompareSnapshots(snapshot.WindowA1, a2, snapshot.Environment.CurrentMode, modeA2);

            bool targetApplied = VerifyTargetState(snapshot.WindowA1, bState, snapshot.Environment.CurrentMode, snapshot.Environment.CurrentMode, targetWidth, targetHeight, borderless);
            bool passed = targetApplied && fixtureStillAlive && diffs.Count == 0 && wdResult.Status == "RESTORED" && wdResult.TriggerReason == "coordinator_terminated";

            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = "crash",
                borderless,
                coordinatorExitCode = coordExitCode,
                targetApplied,
                fixtureStillAliveAtA2 = fixtureStillAlive,
                snapshotPath,
                resultFile,
                a1 = snapshot.WindowA1,
                b = bState,
                a2,
                modeA2,
                diffs,
                watchdog = wdResult
            };
            WriteJsonAtomic($"{prefix}-report.json", report);
            return report;
        }
        finally
        {
            CleanupProcess(coordProc);
            CleanupProcess(watchdogProc);
            if (fixtureHwnd != 0 && Native.IsWindow(fixtureHwnd))
            {
                Native.PostMessageW(fixtureHwnd, Native.WmClose, 0, 0);
                try
                {
                    using var fp = Process.GetProcessById((int)fixturePid);
                    if (!fp.WaitForExit(3000)) fp.Kill();
                }
                catch { }
            }
        }
    }

    static object ExecuteMismatchRefusalScenario(int targetWidth, int targetHeight, string artifactDir, bool borderless)
    {
        using var fixture = SpawnFixture(1280, 720, 120, 120, 120000);
        try
        {
            var env = CaptureAndValidatePreflight();
            var a1 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            var coordId = new ProcessIdentity((uint)Environment.ProcessId, Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));

            ApplyTargetMutation(fixture.Hwnd, a1, targetWidth, targetHeight, borderless);
            var b = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);

            // 1. Identity mismatch (tampered processStartTimeUtc)
            var idSnap = new DurableSnapshot(1, DateTime.UtcNow.ToString("O"), "mismatch-identity", 300, env,
                a1 with { ProcessStartTimeUtc = "1999-01-01T00:00:00.0000000Z" }, coordId, targetWidth, targetHeight);
            var idRes = RunWatchdogRefusalCase(Path.Combine(artifactDir, "mismatch-id"), idSnap);
            var afterId = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            bool idRefusedAndUnchanged = idRes.Status == "REFUSED_IDENTITY_MISMATCH" &&
                                         afterId.Style == b.Style &&
                                         afterId.ExStyle == b.ExStyle &&
                                         afterId.Client.Width == b.Client.Width &&
                                         afterId.Client.Height == b.Client.Height;

            // 2. Topology mismatch (tampered ccdActivePathCount)
            var topoSnap = new DurableSnapshot(1, DateTime.UtcNow.ToString("O"), "mismatch-topology", 300,
                env with { CcdActivePathCount = 2 }, a1, coordId, targetWidth, targetHeight);
            var topoRes = RunWatchdogRefusalCase(Path.Combine(artifactDir, "mismatch-topo"), topoSnap);
            var afterTopo = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            bool topoRefusedAndUnchanged = topoRes.Status == "REFUSED_TOPOLOGY_MISMATCH" &&
                                           afterTopo.Style == b.Style &&
                                           afterTopo.ExStyle == b.ExStyle &&
                                           afterTopo.Client.Width == b.Client.Width &&
                                           afterTopo.Client.Height == b.Client.Height;

            // Cleanly restore fixture before closing
            RestoreFromSnapshot(fixture.Hwnd, a1);
            var a2 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
            var diffs = CompareSnapshots(a1, a2, env.CurrentMode, ReadCurrentMode(env.AdapterDeviceName));

            bool passed = idRefusedAndUnchanged && topoRefusedAndUnchanged && diffs.Count == 0;
            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = "mismatch",
                borderless,
                identityRefusal = new { idRefusedAndUnchanged, watchdog = idRes },
                topologyRefusal = new { topoRefusedAndUnchanged, watchdog = topoRes },
                cleanupRestoreDiffs = diffs
            };
            WriteJsonAtomic(Path.Combine(artifactDir, "mismatch-report.json"), report);
            return report;
        }
        finally
        {
            fixture.CloseCleanly();
        }
    }

    static WatchdogResult RunWatchdogRefusalCase(string prefix, DurableSnapshot snapshot)
    {
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";
        WriteJsonAtomic(snapshotPath, snapshot);

        using var watchdog = SpawnWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
        WaitForWatchdogReady(watchdog, readyFile, 10000);
        if (!watchdog.WaitForExit(5000))
        {
            watchdog.Kill();
            throw new TimeoutException("Watchdog did not exit during mismatch refusal test.");
        }
        return ReadJson<WatchdogResult>(resultFile) ?? throw new InvalidOperationException("Missing mismatch watchdog result.");
    }

    public static int RunCrashCoordinator(string[] args)
    {
        string snapshotPath = GetArg(args, "--snapshot");
        string readyFile = GetArg(args, "--ready-file");
        string resultFile = GetArg(args, "--result-file");
        string disarmFile = GetArg(args, "--disarm-file");
        string bFile = GetArg(args, "--b-file");
        string metaFile = GetArg(args, "--meta-file");
        int targetWidth = int.Parse(GetArg(args, "--width"), CultureInfo.InvariantCulture);
        int targetHeight = int.Parse(GetArg(args, "--height"), CultureInfo.InvariantCulture);
        int timeoutMs = int.Parse(GetArg(args, "--timeout-ms"), CultureInfo.InvariantCulture);
        bool borderless = args.Contains("--borderless");

        var fixture = SpawnFixture(1280, 720, 120, 120, 120000);
        var env = CaptureAndValidatePreflight();
        var a1 = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
        var coordId = new ProcessIdentity((uint)Environment.ProcessId, Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));
        var snapshot = new DurableSnapshot(1, DateTime.UtcNow.ToString("O"), "crash", timeoutMs, env, a1, coordId, targetWidth, targetHeight);
        WriteJsonAtomic(snapshotPath, snapshot);

        var watchdog = SpawnWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
        WaitForWatchdogReady(watchdog, readyFile, 10000);

        ApplyTargetMutation(fixture.Hwnd, a1, targetWidth, targetHeight, borderless);
        var b = CaptureWindowSnapshot(fixture.Hwnd, fixture.Pid, fixture.ProcessStartTimeUtc, env);
        WriteJsonAtomic(bFile, b);

        var meta = new CrashMeta(
            new FixtureInfo($"0x{fixture.Hwnd:X}", fixture.Pid, fixture.ProcessStartTimeUtc),
            watchdog.Id,
            snapshotPath,
            readyFile,
            resultFile,
            disarmFile,
            bFile);
        WriteJsonAtomic(metaFile, meta);

        // Simulate abnormal coordinator termination while fixture and watchdog remain alive.
        Process.GetCurrentProcess().Kill();
        return 137;
    }

    public static int RunWatchdog(string[] args)
    {
        string snapshotPath = GetArg(args, "--snapshot");
        string readyFile = GetArg(args, "--ready-file");
        string resultFile = GetArg(args, "--result-file");
        string disarmFile = GetArg(args, "--disarm-file");

        var snapshot = ReadJson<DurableSnapshot>(snapshotPath) ?? throw new InvalidOperationException("Cannot read snapshot.");
        nint coordHandle = Native.OpenProcess(Native.ProcessSynchronize | Native.ProcessQueryLimitedInformation, false, snapshot.Coordinator.Pid);
        bool coordAliveAtStart = false;
        if (coordHandle != 0)
        {
            string? actualCoordStart = Native.TryGetProcessStartTimeUtc(snapshot.Coordinator.Pid);
            coordAliveAtStart = actualCoordStart == snapshot.Coordinator.ProcessStartTimeUtc &&
                                Native.WaitForSingleObject(coordHandle, 0) == Native.WaitTimeout;
        }

        try
        {
            WriteJsonAtomic(readyFile, new { ready = true, watchdogPid = Environment.ProcessId, timestampUtc = DateTime.UtcNow.ToString("O") });
            Console.Out.WriteLine("WATCHDOG_READY");
            Console.Out.Flush();

            var sw = Stopwatch.StartNew();
            string triggerReason;
            while (true)
            {
                if (File.Exists(disarmFile))
                {
                    WriteJsonAtomic(resultFile, new WatchdogResult("DISARMED", "disarmed", DateTime.UtcNow.ToString("O"), true, true, null, null, [], null));
                    return 0;
                }

                if (!coordAliveAtStart || (coordHandle != 0 && Native.WaitForSingleObject(coordHandle, 25) == Native.WaitObject0))
                {
                    triggerReason = "coordinator_terminated";
                    break;
                }

                if (coordHandle == 0)
                    Thread.Sleep(25);

                if (sw.ElapsedMilliseconds >= snapshot.TimeoutMs)
                {
                    triggerReason = "timeout";
                    break;
                }
            }

            var result = VerifyAndRestoreFromWatchdog(snapshot, triggerReason);
            WriteJsonAtomic(resultFile, result);
            return result.Status == "RESTORED" ? 0 : 2;
        }
        finally
        {
            if (coordHandle != 0) Native.CloseHandle(coordHandle);
        }
    }

    static WatchdogResult VerifyAndRestoreFromWatchdog(DurableSnapshot snapshot, string triggerReason)
    {
        nint hwnd = Native.ParseHandle(snapshot.WindowA1.Hwnd);
        bool aliveBefore = Native.IsWindow(hwnd);

        string? refusal = VerifyIdentityAndTopology(snapshot);
        if (refusal != null)
        {
            return new WatchdogResult(refusal, triggerReason, DateTime.UtcNow.ToString("O"), aliveBefore, Native.IsWindow(hwnd), null, null, [], refusal);
        }

        try
        {
            RestoreFromSnapshot(hwnd, snapshot.WindowA1);
            var env = CaptureAndValidatePreflight();
            var a2 = CaptureWindowSnapshot(hwnd, snapshot.WindowA1.Pid, snapshot.WindowA1.ProcessStartTimeUtc, env);
            var modeA2 = ReadCurrentMode(env.AdapterDeviceName);
            var diffs = CompareSnapshots(snapshot.WindowA1, a2, snapshot.Environment.CurrentMode, modeA2);
            bool aliveAfter = Native.IsWindow(hwnd);
            string status = aliveAfter && diffs.Count == 0 ? "RESTORED" : "RESTORE_FAILED";
            return new WatchdogResult(status, triggerReason, DateTime.UtcNow.ToString("O"), aliveBefore, aliveAfter, a2, modeA2, diffs, diffs.Count > 0 ? string.Join("; ", diffs) : null);
        }
        catch (Exception ex)
        {
            return new WatchdogResult("RESTORE_FAILED", triggerReason, DateTime.UtcNow.ToString("O"), aliveBefore, Native.IsWindow(hwnd), null, null, [], ex.Message);
        }
    }

    static string? VerifyIdentityAndTopology(DurableSnapshot snapshot)
    {
        nint hwnd = Native.ParseHandle(snapshot.WindowA1.Hwnd);
        if (!Native.IsWindow(hwnd)) return "REFUSED_IDENTITY_MISMATCH";
        if (Native.GetWindowClassName(hwnd) != FixtureClassName || snapshot.WindowA1.ClassName != FixtureClassName)
            return "REFUSED_IDENTITY_MISMATCH";
        if (Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid != snapshot.WindowA1.Pid)
            return "REFUSED_IDENTITY_MISMATCH";
        string? startTime = Native.TryGetProcessStartTimeUtc(pid);
        if (string.IsNullOrEmpty(startTime) || startTime != snapshot.WindowA1.ProcessStartTimeUtc)
            return "REFUSED_IDENTITY_MISMATCH";

        try
        {
            var env = CaptureAndValidatePreflight();
            if (env.SessionId != snapshot.Environment.SessionId ||
                env.IsRemoteSession != snapshot.Environment.IsRemoteSession ||
                env.CcdActivePathCount != snapshot.Environment.CcdActivePathCount ||
                env.AdapterDeviceName != snapshot.Environment.AdapterDeviceName ||
                env.MonitorDeviceId != snapshot.Environment.MonitorDeviceId ||
                env.CcdSourceId != snapshot.Environment.CcdSourceId ||
                env.CcdTargetId != snapshot.Environment.CcdTargetId ||
                env.CurrentMode != snapshot.Environment.CurrentMode)
            {
                return "REFUSED_TOPOLOGY_MISMATCH";
            }
        }
        catch
        {
            return "REFUSED_TOPOLOGY_MISMATCH";
        }

        return null;
    }

    public static int RunFixture(string[] args)
    {
        int width = int.Parse(GetArg(args, "--width"), CultureInfo.InvariantCulture);
        int height = int.Parse(GetArg(args, "--height"), CultureInfo.InvariantCulture);
        int x = int.Parse(GetArg(args, "--x"), CultureInfo.InvariantCulture);
        int y = int.Parse(GetArg(args, "--y"), CultureInfo.InvariantCulture);
        uint maxLifetimeMs = uint.Parse(GetArg(args, "--max-lifetime-ms"), CultureInfo.InvariantCulture);

        nint hInstance = Native.GetModuleHandleW(null);
        _wndProcKeepAlive = FixtureWndProc;
        var wc = new Native.WndClassEx
        {
            cbSize = (uint)Marshal.SizeOf<Native.WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_wndProcKeepAlive),
            hInstance = hInstance,
            hbrBackground = 6, // COLOR_WINDOW + 1
            lpszClassName = FixtureClassName
        };
        if (Native.RegisterClassExW(ref wc) == 0)
            throw Native.Failure("RegisterClassExW failed");

        uint style = Native.WsOverlappedWindow | Native.WsVisible;
        uint exStyle = 0;
        uint sysDpi = Native.GetDpiForSystem();
        var rect = new Native.Rect { Left = 0, Top = 0, Right = width, Bottom = height };
        if (!Native.AdjustWindowRectExForDpi(ref rect, style, false, exStyle, sysDpi))
            throw Native.Failure("AdjustWindowRectExForDpi failed");

        nint hwnd = Native.CreateWindowExW(
            exStyle,
            FixtureClassName,
            "PTViewScale-POC-Fixture",
            style,
            x,
            y,
            rect.Right - rect.Left,
            rect.Bottom - rect.Top,
            0,
            0,
            hInstance,
            0);
        if (hwnd == 0)
            throw Native.Failure("CreateWindowExW failed");

        Native.ShowWindow(hwnd, Native.SwShowNormal);
        Native.UpdateWindow(hwnd);
        Native.SetTimer(hwnd, 1, maxLifetimeMs, 0);

        uint pid = (uint)Environment.ProcessId;
        string startTime = Native.TryGetProcessStartTimeUtc(pid) ?? throw new InvalidOperationException("Cannot read fixture start time.");
        Console.Out.WriteLine(JsonSerializer.Serialize(new FixtureInfo($"0x{hwnd:X}", pid, startTime)));
        Console.Out.Flush();

        while (Native.GetMessageW(out var msg, 0, 0, 0) > 0)
        {
            Native.TranslateMessage(ref msg);
            Native.DispatchMessageW(ref msg);
        }
        return 0;
    }

    static nint FixtureWndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == Native.WmTimer)
        {
            Native.DestroyWindow(hwnd);
            return 0;
        }
        if (msg == Native.WmDestroy)
        {
            Native.PostQuitMessage(0);
            return 0;
        }
        return Native.DefWindowProcW(hwnd, msg, wParam, lParam);
    }

    internal static EnvironmentPreflight CaptureAndValidatePreflight()
    {
        var callerCtx = Native.GetThreadDpiAwarenessContext();
        int awareness = Native.Awareness(callerCtx);
        bool isPmV2 = Native.IsPerMonitorV2(callerCtx);
        if (!isPmV2)
            throw new InvalidOperationException($"PerMonitorV2 DPI awareness required before write (callerDpiAwareness={awareness}).");

        bool isRemote = Native.GetSystemMetrics(Native.SmRemoteSession) != 0;
        if (isRemote)
            throw new InvalidOperationException("Remote session detected; write branch blocked.");

        if (!Native.ProcessIdToSessionId((uint)Environment.ProcessId, out uint sessionId))
            throw Native.Failure("ProcessIdToSessionId failed");
        uint activeConsoleSession = Native.WTSGetActiveConsoleSessionId();
        if (sessionId != activeConsoleSession)
            throw new InvalidOperationException($"Session mismatch (process={sessionId}, activeConsole={activeConsoleSession}).");

        var sources = Native.Sources();
        if (sources.Count != 1)
            throw new InvalidOperationException($"Single-monitor condition failed: {sources.Count} active GDI sources.");

        var source = sources[0];
        var attachedMonitors = Native.ChildDevices(source.DeviceName).Where(m => (m.StateFlags & 1) != 0).ToList();
        if (attachedMonitors.Count != 1)
            throw new InvalidOperationException($"Single-monitor condition failed: {attachedMonitors.Count} attached monitors on {source.DeviceName}.");

        var currentMode = ReadCurrentMode(source.DeviceName);
        if (currentMode.Orientation != 0 || currentMode.Width < currentMode.Height)
            throw new InvalidOperationException($"Landscape 0-degree mode required (got {currentMode.Width}x{currentMode.Height}, orientation={currentMode.Orientation}).");

        var (paths, _) = QueryActiveCcdPaths();
        if (paths.Length != 1)
            throw new InvalidOperationException($"CCD single active path condition failed: {paths.Length} active paths.");

        var path = paths[0];
        var srcName = new Native.DisplayConfigSourceDeviceName
        {
            header = new Native.DisplayConfigDeviceInfoHeader
            {
                type = 1,
                size = (uint)Marshal.SizeOf<Native.DisplayConfigSourceDeviceName>(),
                adapterId = path.sourceInfo.adapterId,
                id = path.sourceInfo.id
            }
        };
        int srcRc = Native.DisplayConfigGetDeviceInfo(ref srcName);
        if (srcRc != Native.ErrorSuccess)
            throw new InvalidOperationException($"DisplayConfigGetDeviceInfo(source) failed with {srcRc}.");
        if (!string.Equals(srcName.viewGdiDeviceName, source.DeviceName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"CCD source '{srcName.viewGdiDeviceName}' does not match GDI source '{source.DeviceName}'.");

        var tgtName = new Native.DisplayConfigTargetDeviceName
        {
            header = new Native.DisplayConfigDeviceInfoHeader
            {
                type = 2,
                size = (uint)Marshal.SizeOf<Native.DisplayConfigTargetDeviceName>(),
                adapterId = path.targetInfo.adapterId,
                id = path.targetInfo.id
            }
        };
        int tgtRc = Native.DisplayConfigGetDeviceInfo(ref tgtName);
        if (tgtRc != Native.ErrorSuccess)
            throw new InvalidOperationException($"DisplayConfigGetDeviceInfo(target) failed with {tgtRc}.");

        return new EnvironmentPreflight(
            sessionId,
            activeConsoleSession,
            isRemote,
            isPmV2,
            awareness,
            sources.Count,
            attachedMonitors.Count,
            source.DeviceName,
            source.DeviceString,
            attachedMonitors[0].DeviceID,
            tgtName.monitorFriendlyDeviceName,
            tgtName.monitorDevicePath,
            paths.Length,
            path.sourceInfo.id,
            path.targetInfo.id,
            path.sourceInfo.adapterId.LowPart,
            path.sourceInfo.adapterId.HighPart,
            currentMode);
    }

    static (Native.DisplayConfigPathInfo[] Paths, Native.DisplayConfigModeInfo[] Modes) QueryActiveCcdPaths()
    {
        uint flags = Native.QdcOnlyActivePaths | Native.QdcVirtualModeAware;
        for (int attempt = 0; attempt < 3; attempt++)
        {
            int sizeRc = Native.GetDisplayConfigBufferSizes(flags, out uint pathCount, out uint modeCount);
            if (sizeRc != Native.ErrorSuccess)
                throw new InvalidOperationException($"GetDisplayConfigBufferSizes failed with {sizeRc}.");

            var paths = new Native.DisplayConfigPathInfo[pathCount];
            var modes = new Native.DisplayConfigModeInfo[modeCount];
            int queryRc = Native.QueryDisplayConfig(flags, ref pathCount, paths, ref modeCount, modes, 0);
            if (queryRc == Native.ErrorSuccess)
                return (paths[..(int)pathCount], modes[..(int)modeCount]);
            if (queryRc != Native.ErrorInsufficientBuffer)
                throw new InvalidOperationException($"QueryDisplayConfig failed with {queryRc}.");
        }
        throw new InvalidOperationException("QueryDisplayConfig exceeded retry limit due to topology changes.");
    }

    internal static ModeDto ReadCurrentMode(string deviceName)
    {
        var current = Native.DevMode.Create();
        if (!Native.EnumDisplaySettings(deviceName, -1, ref current))
            throw new InvalidOperationException($"Cannot read current mode for {deviceName}.");
        return ModeDto.From(current);
    }

    internal static WindowSnapshot CaptureWindowSnapshot(
        nint hwnd,
        uint expectedPid,
        string expectedStartTimeUtc,
        EnvironmentPreflight env,
        string expectedClassName = FixtureClassName,
        bool throwOnCoordMismatch = true)
    {
        if (!Native.IsWindow(hwnd))
            throw new InvalidOperationException("Target HWND does not exist.");
        string className = Native.GetWindowClassName(hwnd);
        if (className != expectedClassName)
            throw new InvalidOperationException($"Unexpected window class '{className}' (expected '{expectedClassName}').");
        if (Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid != expectedPid)
            throw new InvalidOperationException($"HWND PID mismatch (expected {expectedPid}, got {pid}).");
        string? startTime = Native.TryGetProcessStartTimeUtc(pid);
        if (string.IsNullOrEmpty(startTime) || startTime != expectedStartTimeUtc)
            throw new InvalidOperationException("Process start time missing or mismatched (fail-closed).");

        nint monitor = Native.MonitorFromWindow(hwnd, 0);
        if (monitor == 0)
            throw new InvalidOperationException("MonitorFromWindow returned null.");
        var monInfo = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfo(monitor, ref monInfo))
            throw Native.Failure("GetMonitorInfo failed");
        if (!string.Equals(monInfo.device, env.AdapterDeviceName, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException($"Window monitor '{monInfo.device}' does not match preflight '{env.AdapterDeviceName}'.");

        if (!Native.GetClientRect(hwnd, out var client)) throw Native.Failure("GetClientRect failed");
        if (!Native.GetWindowRect(hwnd, out var outer)) throw Native.Failure("GetWindowRect failed");
        var clientScreen = Native.GetClientScreenRect(hwnd, client);
        var extendedFrame = Native.TryGetExtendedFrameBounds(hwnd) ?? throw new InvalidOperationException("DwmGetWindowAttribute(DWMWA_EXTENDED_FRAME_BOUNDS) failed.");

        var placement = new Native.Placement { length = Marshal.SizeOf<Native.Placement>() };
        if (!Native.GetWindowPlacement(hwnd, ref placement)) throw Native.Failure("GetWindowPlacement failed");

        long style = Native.WindowLong(hwnd, -16);
        long exStyle = Native.WindowLong(hwnd, -20);
        uint dpi = Native.GetDpiForWindow(hwnd);
        if (dpi == 0) throw new InvalidOperationException("GetDpiForWindow failed.");

        var clientDto = RectDto.From(client);
        var clientScreenDto = RectDto.From(clientScreen);
        var outerDto = RectDto.From(outer);
        var extDto = RectDto.From(extendedFrame);

        bool coordConsistent =
            clientScreenDto.Width == clientDto.Width &&
            clientScreenDto.Height == clientDto.Height &&
            extDto.Left >= outerDto.Left &&
            extDto.Top >= outerDto.Top &&
            extDto.Right <= outerDto.Right &&
            extDto.Bottom <= outerDto.Bottom &&
            clientScreenDto.Left >= extDto.Left &&
            clientScreenDto.Top >= extDto.Top &&
            clientScreenDto.Right <= extDto.Right &&
            clientScreenDto.Bottom <= extDto.Bottom;

        if (throwOnCoordMismatch && !coordConsistent)
            throw new InvalidOperationException("Client/frame coordinate consistency check failed.");

        return new WindowSnapshot(
            $"0x{hwnd:X}",
            className,
            pid,
            startTime,
            monInfo.device,
            dpi,
            Native.Awareness(Native.GetThreadDpiAwarenessContext()),
            Native.Awareness(Native.GetWindowDpiAwarenessContext(hwnd)),
            style,
            exStyle,
            PlacementDto.From(placement),
            clientDto,
            clientScreenDto,
            outerDto,
            extDto,
            coordConsistent);
    }

    static void ApplyTargetMutation(nint hwnd, WindowSnapshot a1, int targetClientWidth, int targetClientHeight, bool borderless)
    {
        if (borderless)
            ApplyBorderlessSameClient(hwnd, a1, targetClientWidth, targetClientHeight);
        else
            ResizeClientAreaOnly(hwnd, a1, targetClientWidth, targetClientHeight);
    }

    static bool VerifyTargetState(WindowSnapshot a1, WindowSnapshot b, ModeDto modeA1, ModeDto modeB, int targetWidth, int targetHeight, bool borderless)
    {
        if (b.Client.Width != targetWidth || b.Client.Height != targetHeight || !b.CoordinateSystemConsistent || modeB != modeA1)
            return false;
        if (borderless)
            return b.Style != a1.Style && (b.Style & StripBorderlessStyle) == 0 && (b.ExStyle & StripBorderlessExStyle) == 0;
        return b.Style == a1.Style && b.ExStyle == a1.ExStyle;
    }

    static void ResizeClientAreaOnly(nint hwnd, WindowSnapshot a1, int targetClientWidth, int targetClientHeight)
    {
        var rect = new Native.Rect { Left = 0, Top = 0, Right = targetClientWidth, Bottom = targetClientHeight };
        if (!Native.AdjustWindowRectExForDpi(ref rect, (uint)a1.Style, false, (uint)a1.ExStyle, a1.Dpi))
            throw Native.Failure("AdjustWindowRectExForDpi failed");

        int outerW = rect.Right - rect.Left;
        int outerH = rect.Bottom - rect.Top;
        if (!Native.SetWindowPos(hwnd, 0, a1.Outer.Left, a1.Outer.Top, outerW, outerH, Native.SwpNoZOrder | Native.SwpNoActivate))
            throw Native.Failure("SetWindowPos failed");

        FlushWindowMessages(hwnd);
    }

    static void ApplyBorderlessSameClient(nint hwnd, WindowSnapshot a1, int targetClientWidth, int targetClientHeight)
    {
        long newStyle = a1.Style & ~StripBorderlessStyle;
        long newExStyle = a1.ExStyle & ~StripBorderlessExStyle;
        Native.SetWindowLongPtrChecked(hwnd, -16, newStyle);
        Native.SetWindowLongPtrChecked(hwnd, -20, newExStyle);

        var rect = new Native.Rect { Left = 0, Top = 0, Right = targetClientWidth, Bottom = targetClientHeight };
        if (!Native.AdjustWindowRectExForDpi(ref rect, (uint)newStyle, false, (uint)newExStyle, a1.Dpi))
            throw Native.Failure("AdjustWindowRectExForDpi failed");

        int outerW = rect.Right - rect.Left;
        int outerH = rect.Bottom - rect.Top;
        int outerX = a1.ClientScreen.Left + rect.Left;
        int outerY = a1.ClientScreen.Top + rect.Top;
        if (!Native.SetWindowPos(hwnd, 0, outerX, outerY, outerW, outerH, Native.SwpFrameChanged | Native.SwpNoZOrder | Native.SwpNoActivate))
            throw Native.Failure("SetWindowPos failed");

        FlushWindowMessages(hwnd);
    }

    internal static void RestoreFromSnapshot(nint hwnd, WindowSnapshot a1)
    {
        Native.SetWindowLongPtrChecked(hwnd, -16, a1.Style);
        Native.SetWindowLongPtrChecked(hwnd, -20, a1.ExStyle);
        if (!Native.SetWindowPos(hwnd, 0, 0, 0, 0, 0, Native.SwpFrameChanged | Native.SwpNoMove | Native.SwpNoSize | Native.SwpNoZOrder | Native.SwpNoActivate))
            throw Native.Failure("SetWindowPos(SWP_FRAMECHANGED) failed");

        var placement = a1.Placement.ToNative();
        if (!Native.SetWindowPlacement(hwnd, ref placement))
            throw Native.Failure("SetWindowPlacement failed");
        FlushWindowMessages(hwnd);
    }

    public static object RunValidateModes(string? requestedDevice)
    {
        var preflight = CaptureAndValidatePreflight();
        string deviceName = requestedDevice ?? preflight.AdapterDeviceName;
        if (!string.Equals(deviceName, preflight.AdapterDeviceName, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Device '{deviceName}' is not the single active GDI source '{preflight.AdapterDeviceName}'.");

        var preCurrent = ReadCurrentMode(deviceName);
        var preRegistry = ReadRegistryMode(deviceName);

        var enumerated = new List<Native.DevMode>();
        for (int i = 0; ; i++)
        {
            var mode = Native.DevMode.Create();
            if (!Native.EnumDisplaySettings(deviceName, i, ref mode)) break;
            if (mode.dmDisplayOrientation == 0 && mode.dmBitsPerPel == 32 && mode.dmPelsWidth >= mode.dmPelsHeight)
                enumerated.Add(mode);
        }

        (uint Width, uint Height)[] candidates =
        [
            (2560, 1600), (2560, 1440), (1920, 1080), (1280, 720),
            (2160, 1440), (1920, 1440), (1800, 1440), (1440, 1080),
            (1350, 1080), (1200, 1080), (1600, 1440), (1080, 1080),
            (2560, 1080), (2560, 720)
        ];

        var results = new List<object>();
        foreach (var (w, h) in candidates)
        {
            var matches = enumerated.Where(m => m.dmPelsWidth == w && m.dmPelsHeight == h).ToList();
            if (matches.Count == 0)
            {
                results.Add(new
                {
                    resolution = $"{w}x{h}",
                    width = w,
                    height = h,
                    enumerated = false,
                    status = "UNSUPPORTED",
                    cdsTestCode = (int?)null,
                    cdsTestName = (string?)null,
                    testedRefreshHz = (uint?)null,
                    reason = "not enumerated by EnumDisplaySettingsW"
                });
                continue;
            }

            var chosen = matches
                .OrderByDescending(m => m.dmDisplayFrequency == preCurrent.RefreshHz ? 1 : 0)
                .ThenByDescending(m => m.dmDisplayFrequency)
                .First();

            var dm = Native.DevMode.Create();
            dm.dmPelsWidth = chosen.dmPelsWidth;
            dm.dmPelsHeight = chosen.dmPelsHeight;
            dm.dmBitsPerPel = chosen.dmBitsPerPel;
            dm.dmDisplayFrequency = chosen.dmDisplayFrequency;
            dm.dmDisplayOrientation = chosen.dmDisplayOrientation;
            dm.dmFields = Native.DmPelsWidth | Native.DmPelsHeight | Native.DmBitsPerPel | Native.DmDisplayFrequency | Native.DmDisplayOrientation;

            int rc = Native.ChangeDisplaySettingsExW(deviceName, ref dm, 0, Native.CdsTest, 0);
            string rcName = rc switch
            {
                0 => "DISP_CHANGE_SUCCESSFUL",
                1 => "DISP_CHANGE_RESTART",
                -1 => "DISP_CHANGE_FAILED",
                -2 => "DISP_CHANGE_BADMODE",
                -3 => "DISP_CHANGE_NOTUPDATED",
                -4 => "DISP_CHANGE_BADFLAGS",
                -5 => "DISP_CHANGE_BADPARAM",
                -6 => "DISP_CHANGE_BADDUALVIEW",
                _ => $"DISP_CHANGE_UNKNOWN_{rc}"
            };
            string status = rc switch
            {
                0 => "SUPPORTED",
                -2 => "UNSUPPORTED",
                -3 or -6 => "BLOCKED",
                _ => "FAIL"
            };

            results.Add(new
            {
                resolution = $"{w}x{h}",
                width = w,
                height = h,
                enumerated = true,
                status,
                cdsTestCode = (int?)rc,
                cdsTestName = rcName,
                testedRefreshHz = (uint?)chosen.dmDisplayFrequency,
                reason = status == "SUPPORTED" ? "EnumDisplaySettingsW + CDS_TEST succeeded" : $"CDS_TEST returned {rcName} ({rc})"
            });
        }

        var postCurrent = ReadCurrentMode(deviceName);
        var postRegistry = ReadRegistryMode(deviceName);
        bool currentModeUnchanged = preCurrent == postCurrent;
        bool registryModeUnchanged = preRegistry == postRegistry;
        if (!currentModeUnchanged || !registryModeUnchanged)
            throw new InvalidOperationException("Display mode or registry mode changed unexpectedly during CDS_TEST validation.");

        return new
        {
            device = deviceName,
            preflight,
            enumeratedLandscape32bppCount = enumerated.Count,
            preCurrentMode = preCurrent,
            preRegistryMode = preRegistry,
            postCurrentMode = postCurrent,
            postRegistryMode = postRegistry,
            currentModeUnchanged,
            registryModeUnchanged,
            matrix = results
        };
    }

    internal static ModeDto ReadRegistryMode(string deviceName)
    {
        var registry = Native.DevMode.Create();
        if (!Native.EnumDisplaySettings(deviceName, -2, ref registry))
            throw new InvalidOperationException($"Cannot read registry mode for {deviceName}.");
        return ModeDto.From(registry);
    }

    internal static void FlushWindowMessages(nint hwnd)
    {
        Native.SendMessageTimeoutW(hwnd, Native.WmNull, 0, 0, Native.SmtoAbortIfHung, 2000, out _);
        Thread.Sleep(80);
    }

    internal static List<string> CompareSnapshots(WindowSnapshot a1, WindowSnapshot a2, ModeDto modeA1, ModeDto modeA2)
    {
        var diffs = new List<string>();
        if (a1.Style != a2.Style) diffs.Add($"style: {a1.Style} != {a2.Style}");
        if (a1.ExStyle != a2.ExStyle) diffs.Add($"exStyle: {a1.ExStyle} != {a2.ExStyle}");
        if (a1.Dpi != a2.Dpi) diffs.Add($"dpi: {a1.Dpi} != {a2.Dpi}");
        if (a1.Placement != a2.Placement) diffs.Add($"placement: {a1.Placement} != {a2.Placement}");
        if (a1.Client != a2.Client) diffs.Add($"client: {a1.Client} != {a2.Client}");
        if (a1.ClientScreen != a2.ClientScreen) diffs.Add($"clientScreen: {a1.ClientScreen} != {a2.ClientScreen}");
        if (a1.Outer != a2.Outer) diffs.Add($"outer: {a1.Outer} != {a2.Outer}");
        if (a1.ExtendedFrame != a2.ExtendedFrame) diffs.Add($"extendedFrame: {a1.ExtendedFrame} != {a2.ExtendedFrame}");
        if (modeA1 != modeA2) diffs.Add($"displayMode: {modeA1} != {modeA2}");
        return diffs;
    }

    sealed class FixtureHandle : IDisposable
    {
        public Process Process { get; }
        public nint Hwnd { get; }
        public uint Pid { get; }
        public string ProcessStartTimeUtc { get; }

        public FixtureHandle(Process process, nint hwnd, uint pid, string startTimeUtc)
        {
            Process = process;
            Hwnd = hwnd;
            Pid = pid;
            ProcessStartTimeUtc = startTimeUtc;
        }

        public void CloseCleanly()
        {
            try
            {
                if (!Process.HasExited)
                {
                    if (Native.IsWindow(Hwnd))
                        Native.PostMessageW(Hwnd, Native.WmClose, 0, 0);
                    if (!Process.WaitForExit(3000))
                    {
                        Process.Kill();
                        Process.WaitForExit(2000);
                    }
                }
            }
            catch { }
        }

        public void Dispose()
        {
            CloseCleanly();
            Process.Dispose();
        }
    }

    static FixtureHandle SpawnFixture(int width, int height, int x, int y, int maxLifetimeMs)
    {
        var proc = StartSelfProcess(
            "--internal-fixture",
            "--width", width.ToString(CultureInfo.InvariantCulture),
            "--height", height.ToString(CultureInfo.InvariantCulture),
            "--x", x.ToString(CultureInfo.InvariantCulture),
            "--y", y.ToString(CultureInfo.InvariantCulture),
            "--max-lifetime-ms", maxLifetimeMs.ToString(CultureInfo.InvariantCulture));

        var lineTask = proc.StandardOutput.ReadLineAsync();
        if (!lineTask.Wait(10000) || string.IsNullOrWhiteSpace(lineTask.Result))
        {
            string err = proc.StandardError.ReadToEnd();
            CleanupProcess(proc);
            throw new InvalidOperationException($"Fixture failed to start. StdErr: {err}");
        }

        var info = JsonSerializer.Deserialize<FixtureInfo>(lineTask.Result) ?? throw new InvalidOperationException("Invalid fixture startup JSON.");
        return new FixtureHandle(proc, Native.ParseHandle(info.Hwnd), info.Pid, info.ProcessStartTimeUtc);
    }

    static Process SpawnWatchdog(string snapshotPath, string readyFile, string resultFile, string disarmFile) =>
        StartSelfProcess(
            "--internal-watchdog",
            "--snapshot", snapshotPath,
            "--ready-file", readyFile,
            "--result-file", resultFile,
            "--disarm-file", disarmFile);

    internal static void WaitForWatchdogReady(Process watchdog, string readyFile, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (File.Exists(readyFile)) return;
            if (watchdog.HasExited)
            {
                string err = watchdog.StandardError.ReadToEnd();
                throw new InvalidOperationException($"Watchdog exited before ready (code={watchdog.ExitCode}). StdErr: {err}");
            }
            Thread.Sleep(20);
        }
        throw new TimeoutException("Timed out waiting for watchdog readiness.");
    }

    internal static Process StartSelfProcess(params string[] cliArgs)
    {
        string exePath = Environment.ProcessPath ?? throw new InvalidOperationException("Environment.ProcessPath is null.");
        string entryDll = Assembly.GetEntryAssembly()?.Location ?? throw new InvalidOperationException("Entry assembly location is null.");
        bool viaDotnet = Path.GetFileName(exePath).Equals("dotnet.exe", StringComparison.OrdinalIgnoreCase);

        var psi = new ProcessStartInfo
        {
            FileName = exePath,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        if (viaDotnet) psi.ArgumentList.Add(entryDll);
        foreach (var a in cliArgs) psi.ArgumentList.Add(a);

        var proc = new Process { StartInfo = psi };
        if (!proc.Start()) throw new InvalidOperationException($"Failed to start child process: {exePath}");
        return proc;
    }

    internal static void CleanupProcess(Process? proc)
    {
        if (proc == null) return;
        try
        {
            if (!proc.HasExited)
            {
                proc.Kill();
                proc.WaitForExit(2000);
            }
        }
        catch { }
        finally { proc.Dispose(); }
    }

    internal static string GetArg(string[] args, string name)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == name) return args[i + 1];
        }
        throw new ArgumentException($"Missing required argument: {name}");
    }

    internal static void WriteJsonAtomic(string path, object value)
    {
        string dir = Path.GetDirectoryName(path)!;
        Directory.CreateDirectory(dir);
        string tmp = $"{path}.{Guid.NewGuid():N}.tmp";
        File.WriteAllText(tmp, JsonSerializer.Serialize(value, JsonOpts));
        File.Move(tmp, path, overwrite: true);
    }

    internal static T? ReadJson<T>(string path) =>
        File.Exists(path) ? JsonSerializer.Deserialize<T>(File.ReadAllText(path)) : default;
}
