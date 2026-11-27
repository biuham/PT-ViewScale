using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Text.Json.Serialization;

static class DisplaySwitchVerifier
{
    const string HotkeyWindowClassName = "PTViewScale.POC.HotkeyWindow";
    static Native.WndProcDelegate? _hotkeyWndProcKeepAlive;

    public sealed record DisplayDurableSnapshot(
        int SchemaVersion,
        string CreatedUtc,
        string Scenario,
        int TimeoutMs,
        SelfResizeVerifier.EnvironmentPreflight Environment,
        SelfResizeVerifier.ModeDto PreRegistryMode,
        SelfResizeVerifier.ProcessIdentity Coordinator,
        uint TargetWidth,
        uint TargetHeight,
        SelfResizeVerifier.ModeDto TargetMode);

    public sealed record DisplayWatchdogReady(
        [property: JsonPropertyName("ready")] bool Ready,
        [property: JsonPropertyName("watchdogPid")] int WatchdogPid,
        [property: JsonPropertyName("hotkeyHwnd")] string HotkeyHwnd,
        [property: JsonPropertyName("hotkeyId")] int HotkeyId,
        [property: JsonPropertyName("hotkeyCombo")] string HotkeyCombo,
        [property: JsonPropertyName("hotkeyRegistered")] bool HotkeyRegistered,
        [property: JsonPropertyName("timestampUtc")] string TimestampUtc);

    public sealed record DisplayWatchdogResult(
        string Status,
        string TriggerReason,
        string TimestampUtc,
        string HotkeyCombo,
        bool HotkeyRegistered,
        SelfResizeVerifier.ModeDto? ModeA2,
        SelfResizeVerifier.ModeDto? RegistryModeA2,
        SelfResizeVerifier.EnvironmentPreflight? PreflightA2,
        List<string> Diffs,
        string? Error);

    public sealed record DisplayCrashMeta(
        int WatchdogPid,
        string SnapshotPath,
        string ReadyFile,
        string ResultFile,
        string DisarmFile,
        string BFile);

    public static object RunVerifyDisplaySwitch(string[] args)
    {
        string scenario = "all";
        uint targetWidth = 1920;
        uint targetHeight = 1080;
        int timeoutMs = 10000;
        string? artifactDir = null;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--scenario" when i + 1 < args.Length:
                    scenario = args[++i].ToLowerInvariant();
                    break;
                case "--width" when i + 1 < args.Length && uint.TryParse(args[++i], out uint w) && w >= 200:
                    targetWidth = w;
                    break;
                case "--height" when i + 1 < args.Length && uint.TryParse(args[++i], out uint h) && h >= 200:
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

        if (scenario is not ("normal" or "panic" or "timeout" or "crash" or "mismatch" or "all"))
            throw new ArgumentException("Invalid --scenario; expected normal | panic | timeout | crash | mismatch | all.");
        if (targetWidth < targetHeight)
            throw new ArgumentException($"Target resolution {targetWidth}x{targetHeight} must be landscape (width >= height).");

        var preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
        if (targetWidth == preflight.CurrentMode.Width && targetHeight == preflight.CurrentMode.Height)
            throw new ArgumentException($"Target resolution {targetWidth}x{targetHeight} must differ from current mode.");

        var preRegistry = SelfResizeVerifier.ReadRegistryMode(preflight.AdapterDeviceName);
        var targetMode = ResolveAndValidateModes(preflight.AdapterDeviceName, targetWidth, targetHeight, preflight.CurrentMode);

        artifactDir ??= Path.Combine(Directory.GetCurrentDirectory(), ".scratch", $"poc-hydro-003-{DateTime.UtcNow:yyyyMMdd-HHmmss}");
        Directory.CreateDirectory(artifactDir);

        var results = new Dictionary<string, object>();
        if (scenario is "normal" or "all")
            results["normal"] = ExecuteNormalPanicOrTimeout("normal", preflight, preRegistry, targetMode, timeoutMs, artifactDir);
        if (scenario is "panic" or "all")
            results["panic"] = ExecuteNormalPanicOrTimeout("panic", preflight, preRegistry, targetMode, timeoutMs, artifactDir);
        if (scenario is "timeout" or "all")
            results["timeout"] = ExecuteNormalPanicOrTimeout("timeout", preflight, preRegistry, targetMode, timeoutMs, artifactDir);
        if (scenario is "crash" or "all")
            results["crash"] = ExecuteCrashScenario(preflight, preRegistry, targetMode, timeoutMs, artifactDir);
        if (scenario is "mismatch" or "all")
            results["mismatch"] = ExecuteMismatchScenario(preflight, preRegistry, targetMode, artifactDir);

        bool allPassed = results.Values.All(r =>
        {
            var json = JsonSerializer.SerializeToElement(r);
            return json.TryGetProperty("status", out var st) && st.GetString() == "PASS";
        });

        var summary = new
        {
            status = allPassed ? "PASS" : "FAIL",
            artifactDir,
            preflightA1 = preflight,
            preRegistryMode = preRegistry,
            targetMode,
            scenarios = results
        };
        SelfResizeVerifier.WriteJsonAtomic(Path.Combine(artifactDir, "summary.json"), summary);
        return summary;
    }

    static object ExecuteNormalPanicOrTimeout(
        string mode,
        SelfResizeVerifier.EnvironmentPreflight a1Preflight,
        SelfResizeVerifier.ModeDto preRegistry,
        SelfResizeVerifier.ModeDto targetMode,
        int timeoutMs,
        string artifactDir)
    {
        string prefix = Path.Combine(artifactDir, mode);
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";

        Process? watchdog = null;
        try
        {
            var coordId = new SelfResizeVerifier.ProcessIdentity(
                (uint)Environment.ProcessId,
                Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));
            var snapshot = new DisplayDurableSnapshot(
                1, DateTime.UtcNow.ToString("O"), mode, timeoutMs, a1Preflight, preRegistry, coordId,
                targetMode.Width, targetMode.Height, targetMode);
            SelfResizeVerifier.WriteJsonAtomic(snapshotPath, snapshot);

            watchdog = SpawnDisplayWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
            SelfResizeVerifier.WaitForWatchdogReady(watchdog, readyFile, 10000);
            var ready = SelfResizeVerifier.ReadJson<DisplayWatchdogReady>(readyFile)
                ?? throw new InvalidOperationException("Missing display watchdog ready file.");

            ApplyTransientMode(a1Preflight.AdapterDeviceName, targetMode);
            var modeB = SelfResizeVerifier.ReadCurrentMode(a1Preflight.AdapterDeviceName);
            var registryB = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
            bool switchedToB = modeB.Width == targetMode.Width &&
                               modeB.Height == targetMode.Height &&
                               modeB.RefreshHz == targetMode.RefreshHz &&
                               modeB.Orientation == 0 &&
                               registryB == preRegistry;

            DisplayWatchdogResult? wdResult;
            SelfResizeVerifier.EnvironmentPreflight a2Preflight;
            SelfResizeVerifier.ModeDto modeA2;
            SelfResizeVerifier.ModeDto registryA2;
            List<string> diffs;

            if (mode == "normal")
            {
                string? refusal = VerifyDisplayTopology(snapshot);
                if (refusal != null) throw new InvalidOperationException($"Pre-restore topology check failed: {refusal}");

                ApplyTransientMode(a1Preflight.AdapterDeviceName, a1Preflight.CurrentMode);
                a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
                modeA2 = a2Preflight.CurrentMode;
                registryA2 = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
                diffs = CompareDisplayPreflights(a1Preflight, a2Preflight, preRegistry, registryA2);

                File.WriteAllText(disarmFile, DateTime.UtcNow.ToString("O"));
                if (!watchdog.WaitForExit(5000))
                {
                    watchdog.Kill();
                    throw new TimeoutException("Display watchdog did not exit after disarm.");
                }
                wdResult = SelfResizeVerifier.ReadJson<DisplayWatchdogResult>(resultFile);
            }
            else if (mode == "panic")
            {
                nint hotkeyHwnd = Native.ParseHandle(ready.HotkeyHwnd);
                if (!Native.PostMessageW(hotkeyHwnd, Native.WmHotkey, ready.HotkeyId, 0))
                    throw Native.Failure("PostMessageW(WM_HOTKEY) failed");

                if (!watchdog.WaitForExit(8000))
                {
                    watchdog.Kill();
                    throw new TimeoutException("Display watchdog did not complete panic hotkey restore in time.");
                }
                wdResult = SelfResizeVerifier.ReadJson<DisplayWatchdogResult>(resultFile);
                a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
                modeA2 = a2Preflight.CurrentMode;
                registryA2 = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
                diffs = CompareDisplayPreflights(a1Preflight, a2Preflight, preRegistry, registryA2);
            }
            else
            {
                if (!watchdog.WaitForExit(timeoutMs + 8000))
                {
                    watchdog.Kill();
                    throw new TimeoutException("Display watchdog did not complete timeout auto-revert in time.");
                }
                wdResult = SelfResizeVerifier.ReadJson<DisplayWatchdogResult>(resultFile);
                a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
                modeA2 = a2Preflight.CurrentMode;
                registryA2 = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
                diffs = CompareDisplayPreflights(a1Preflight, a2Preflight, preRegistry, registryA2);
            }

            bool expectedWatchdog = mode switch
            {
                "normal" => wdResult?.Status == "DISARMED" && wdResult.TriggerReason == "disarmed",
                "panic" => wdResult?.Status == "RESTORED" && wdResult.TriggerReason == "panic_hotkey" && wdResult.HotkeyRegistered,
                _ => wdResult?.Status == "RESTORED" && wdResult.TriggerReason == "timeout"
            };
            bool passed = switchedToB && ready.HotkeyRegistered && expectedWatchdog && diffs.Count == 0;

            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = mode,
                switchedToB,
                hotkeyCombo = ready.HotkeyCombo,
                hotkeyRegistered = ready.HotkeyRegistered,
                snapshotPath,
                resultFile,
                modeA1 = a1Preflight.CurrentMode,
                preRegistryMode = preRegistry,
                modeB,
                registryB,
                modeA2,
                registryA2,
                diffs,
                watchdog = wdResult
            };
            SelfResizeVerifier.WriteJsonAtomic($"{prefix}-report.json", report);
            return report;
        }
        finally
        {
            SelfResizeVerifier.CleanupProcess(watchdog);
            EnsureRestoredToA1(a1Preflight.AdapterDeviceName, a1Preflight.CurrentMode);
        }
    }

    static object ExecuteCrashScenario(
        SelfResizeVerifier.EnvironmentPreflight a1Preflight,
        SelfResizeVerifier.ModeDto preRegistry,
        SelfResizeVerifier.ModeDto targetMode,
        int timeoutMs,
        string artifactDir)
    {
        string prefix = Path.Combine(artifactDir, "crash");
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";
        string bFile = $"{prefix}-b.json";
        string metaFile = $"{prefix}-meta.json";

        var coordProc = SelfResizeVerifier.StartSelfProcess(
            "--internal-display-crash-coordinator",
            "--snapshot", snapshotPath,
            "--ready-file", readyFile,
            "--result-file", resultFile,
            "--disarm-file", disarmFile,
            "--b-file", bFile,
            "--meta-file", metaFile,
            "--width", targetMode.Width.ToString(CultureInfo.InvariantCulture),
            "--height", targetMode.Height.ToString(CultureInfo.InvariantCulture),
            "--timeout-ms", timeoutMs.ToString(CultureInfo.InvariantCulture));

        Process? watchdogProc = null;
        try
        {
            if (!coordProc.WaitForExit(15000))
            {
                coordProc.Kill();
                throw new TimeoutException("Display crash coordinator did not terminate as expected.");
            }
            int coordExitCode = coordProc.ExitCode;
            if (coordExitCode == 0)
                throw new InvalidOperationException("Display crash coordinator exited with 0 instead of abnormal termination.");

            var meta = SelfResizeVerifier.ReadJson<DisplayCrashMeta>(metaFile) ?? throw new InvalidOperationException("Missing display crash-meta.json.");
            try
            {
                watchdogProc = Process.GetProcessById(meta.WatchdogPid);
                if (!watchdogProc.WaitForExit(10000))
                {
                    watchdogProc.Kill();
                    throw new TimeoutException("Display watchdog did not finish restore after coordinator crash.");
                }
            }
            catch (ArgumentException)
            {
                var sw = Stopwatch.StartNew();
                while (!File.Exists(resultFile) && sw.ElapsedMilliseconds < 3000) Thread.Sleep(20);
            }

            var wdResult = SelfResizeVerifier.ReadJson<DisplayWatchdogResult>(resultFile) ?? throw new InvalidOperationException("Missing display watchdog result file.");
            var snapshot = SelfResizeVerifier.ReadJson<DisplayDurableSnapshot>(snapshotPath) ?? throw new InvalidOperationException("Missing display snapshot file.");
            var ready = SelfResizeVerifier.ReadJson<DisplayWatchdogReady>(readyFile) ?? throw new InvalidOperationException("Missing display ready file.");
            var modeB = SelfResizeVerifier.ReadJson<SelfResizeVerifier.ModeDto>(bFile) ?? throw new InvalidOperationException("Missing display B mode file.");

            var a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var modeA2 = a2Preflight.CurrentMode;
            var registryA2 = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
            var diffs = CompareDisplayPreflights(snapshot.Environment, a2Preflight, snapshot.PreRegistryMode, registryA2);

            bool switchedToB = modeB.Width == targetMode.Width && modeB.Height == targetMode.Height && modeB.RefreshHz == targetMode.RefreshHz;
            bool passed = switchedToB &&
                          ready.HotkeyRegistered &&
                          wdResult.Status == "RESTORED" &&
                          wdResult.TriggerReason == "coordinator_terminated" &&
                          diffs.Count == 0;

            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = "crash",
                coordinatorExitCode = coordExitCode,
                switchedToB,
                hotkeyCombo = ready.HotkeyCombo,
                hotkeyRegistered = ready.HotkeyRegistered,
                snapshotPath,
                resultFile,
                modeA1 = snapshot.Environment.CurrentMode,
                preRegistryMode = snapshot.PreRegistryMode,
                modeB,
                modeA2,
                registryA2,
                diffs,
                watchdog = wdResult
            };
            SelfResizeVerifier.WriteJsonAtomic($"{prefix}-report.json", report);
            return report;
        }
        finally
        {
            SelfResizeVerifier.CleanupProcess(coordProc);
            SelfResizeVerifier.CleanupProcess(watchdogProc);
            EnsureRestoredToA1(a1Preflight.AdapterDeviceName, a1Preflight.CurrentMode);
        }
    }

    static object ExecuteMismatchScenario(
        SelfResizeVerifier.EnvironmentPreflight a1Preflight,
        SelfResizeVerifier.ModeDto preRegistry,
        SelfResizeVerifier.ModeDto targetMode,
        string artifactDir)
    {
        try
        {
            var coordId = new SelfResizeVerifier.ProcessIdentity(
                (uint)Environment.ProcessId,
                Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));

            ApplyTransientMode(a1Preflight.AdapterDeviceName, targetMode);
            var modeB = SelfResizeVerifier.ReadCurrentMode(a1Preflight.AdapterDeviceName);
            var registryB = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);

            // 1. Tampered MonitorDeviceId
            var monSnap = new DisplayDurableSnapshot(
                1, DateTime.UtcNow.ToString("O"), "mismatch-monitor", 300,
                a1Preflight with { MonitorDeviceId = "MONITOR\\TAMPERED\\0000" },
                preRegistry, coordId, targetMode.Width, targetMode.Height, targetMode);
            var monRes = RunWatchdogRefusalCase(Path.Combine(artifactDir, "mismatch-monitor"), monSnap);
            var afterMon = SelfResizeVerifier.ReadCurrentMode(a1Preflight.AdapterDeviceName);
            bool monitorRefusedAndUnchanged = monRes.Status == "REFUSED_TOPOLOGY_MISMATCH" && afterMon == modeB;

            // 2. Tampered CcdActivePathCount
            var ccdSnap = new DisplayDurableSnapshot(
                1, DateTime.UtcNow.ToString("O"), "mismatch-ccd", 300,
                a1Preflight with { CcdActivePathCount = 2 },
                preRegistry, coordId, targetMode.Width, targetMode.Height, targetMode);
            var ccdRes = RunWatchdogRefusalCase(Path.Combine(artifactDir, "mismatch-ccd"), ccdSnap);
            var afterCcd = SelfResizeVerifier.ReadCurrentMode(a1Preflight.AdapterDeviceName);
            bool ccdRefusedAndUnchanged = ccdRes.Status == "REFUSED_TOPOLOGY_MISMATCH" && afterCcd == modeB;

            // Cleanly restore A1 using untampered snapshot
            ApplyTransientMode(a1Preflight.AdapterDeviceName, a1Preflight.CurrentMode);
            var a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var modeA2 = a2Preflight.CurrentMode;
            var registryA2 = SelfResizeVerifier.ReadRegistryMode(a1Preflight.AdapterDeviceName);
            var diffs = CompareDisplayPreflights(a1Preflight, a2Preflight, preRegistry, registryA2);

            bool passed = monitorRefusedAndUnchanged && ccdRefusedAndUnchanged && registryB == preRegistry && diffs.Count == 0;
            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                scenario = "mismatch",
                modeA1 = a1Preflight.CurrentMode,
                modeB,
                registryB,
                modeA2,
                registryA2,
                monitorRefusal = new { monitorRefusedAndUnchanged, watchdog = monRes },
                ccdRefusal = new { ccdRefusedAndUnchanged, watchdog = ccdRes },
                cleanupRestoreDiffs = diffs
            };
            SelfResizeVerifier.WriteJsonAtomic(Path.Combine(artifactDir, "mismatch-report.json"), report);
            return report;
        }
        finally
        {
            EnsureRestoredToA1(a1Preflight.AdapterDeviceName, a1Preflight.CurrentMode);
        }
    }

    static DisplayWatchdogResult RunWatchdogRefusalCase(string prefix, DisplayDurableSnapshot snapshot)
    {
        string snapshotPath = $"{prefix}-snapshot.json";
        string readyFile = $"{prefix}-watchdog.ready";
        string resultFile = $"{prefix}-watchdog-result.json";
        string disarmFile = $"{prefix}-watchdog.disarm";
        SelfResizeVerifier.WriteJsonAtomic(snapshotPath, snapshot);

        using var watchdog = SpawnDisplayWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
        SelfResizeVerifier.WaitForWatchdogReady(watchdog, readyFile, 10000);
        if (!watchdog.WaitForExit(5000))
        {
            watchdog.Kill();
            throw new TimeoutException("Display watchdog did not exit during mismatch refusal test.");
        }
        return SelfResizeVerifier.ReadJson<DisplayWatchdogResult>(resultFile)
            ?? throw new InvalidOperationException("Missing display mismatch watchdog result.");
    }

    public static int RunDisplayCrashCoordinator(string[] args)
    {
        string snapshotPath = SelfResizeVerifier.GetArg(args, "--snapshot");
        string readyFile = SelfResizeVerifier.GetArg(args, "--ready-file");
        string resultFile = SelfResizeVerifier.GetArg(args, "--result-file");
        string disarmFile = SelfResizeVerifier.GetArg(args, "--disarm-file");
        string bFile = SelfResizeVerifier.GetArg(args, "--b-file");
        string metaFile = SelfResizeVerifier.GetArg(args, "--meta-file");
        uint targetWidth = uint.Parse(SelfResizeVerifier.GetArg(args, "--width"), CultureInfo.InvariantCulture);
        uint targetHeight = uint.Parse(SelfResizeVerifier.GetArg(args, "--height"), CultureInfo.InvariantCulture);
        int timeoutMs = int.Parse(SelfResizeVerifier.GetArg(args, "--timeout-ms"), CultureInfo.InvariantCulture);

        var preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
        var preRegistry = SelfResizeVerifier.ReadRegistryMode(preflight.AdapterDeviceName);
        var targetMode = ResolveAndValidateModes(preflight.AdapterDeviceName, targetWidth, targetHeight, preflight.CurrentMode);
        var coordId = new SelfResizeVerifier.ProcessIdentity(
            (uint)Environment.ProcessId,
            Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));

        var snapshot = new DisplayDurableSnapshot(
            1, DateTime.UtcNow.ToString("O"), "crash", timeoutMs, preflight, preRegistry, coordId,
            targetMode.Width, targetMode.Height, targetMode);
        SelfResizeVerifier.WriteJsonAtomic(snapshotPath, snapshot);

        var watchdog = SpawnDisplayWatchdog(snapshotPath, readyFile, resultFile, disarmFile);
        SelfResizeVerifier.WaitForWatchdogReady(watchdog, readyFile, 10000);

        ApplyTransientMode(preflight.AdapterDeviceName, targetMode);
        var modeB = SelfResizeVerifier.ReadCurrentMode(preflight.AdapterDeviceName);
        SelfResizeVerifier.WriteJsonAtomic(bFile, modeB);

        var meta = new DisplayCrashMeta(watchdog.Id, snapshotPath, readyFile, resultFile, disarmFile, bFile);
        SelfResizeVerifier.WriteJsonAtomic(metaFile, meta);

        Process.GetCurrentProcess().Kill();
        return 137;
    }

    public static int RunDisplayWatchdog(string[] args)
    {
        string snapshotPath = SelfResizeVerifier.GetArg(args, "--snapshot");
        string readyFile = SelfResizeVerifier.GetArg(args, "--ready-file");
        string resultFile = SelfResizeVerifier.GetArg(args, "--result-file");
        string disarmFile = SelfResizeVerifier.GetArg(args, "--disarm-file");

        var snapshot = SelfResizeVerifier.ReadJson<DisplayDurableSnapshot>(snapshotPath)
            ?? throw new InvalidOperationException("Cannot read display snapshot.");

        nint coordHandle = Native.OpenProcess(Native.ProcessSynchronize | Native.ProcessQueryLimitedInformation, false, snapshot.Coordinator.Pid);
        bool coordAliveAtStart = false;
        if (coordHandle != 0)
        {
            string? actualCoordStart = Native.TryGetProcessStartTimeUtc(snapshot.Coordinator.Pid);
            coordAliveAtStart = actualCoordStart == snapshot.Coordinator.ProcessStartTimeUtc &&
                                Native.WaitForSingleObject(coordHandle, 0) == Native.WaitTimeout;
        }

        nint hotkeyHwnd = 0;
        const int hotkeyId = 1;
        bool hotkeyRegistered = false;
        string hotkeyCombo = "";

        try
        {
            nint hInstance = Native.GetModuleHandleW(null);
            _hotkeyWndProcKeepAlive = HotkeyWndProc;
            var wc = new Native.WndClassEx
            {
                cbSize = (uint)Marshal.SizeOf<Native.WndClassEx>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_hotkeyWndProcKeepAlive),
                hInstance = hInstance,
                lpszClassName = HotkeyWindowClassName
            };
            if (Native.RegisterClassExW(ref wc) == 0)
                throw Native.Failure("RegisterClassExW(HotkeyWindow) failed");

            hotkeyHwnd = Native.CreateWindowExW(0, HotkeyWindowClassName, "PTViewScale-Hotkey", 0, 0, 0, 0, 0, 0, 0, hInstance, 0);
            if (hotkeyHwnd == 0)
                throw Native.Failure("CreateWindowExW(HotkeyWindow) failed");

            (hotkeyCombo, hotkeyRegistered) = RegisterPanicHotkey(hotkeyHwnd, hotkeyId);
            if (Native.SetTimer(hotkeyHwnd, 1, 25, 0) == 0)
                throw Native.Failure("SetTimer failed");

            SelfResizeVerifier.WriteJsonAtomic(readyFile, new DisplayWatchdogReady(
                true,
                Environment.ProcessId,
                $"0x{hotkeyHwnd:X}",
                hotkeyId,
                hotkeyCombo,
                hotkeyRegistered,
                DateTime.UtcNow.ToString("O")));

            var sw = Stopwatch.StartNew();
            string triggerReason;
            while (true)
            {
                int gm = Native.GetMessageW(out var msg, 0, 0, 0);
                if (gm <= 0)
                {
                    triggerReason = "message_loop_ended";
                    break;
                }

                if (msg.message == Native.WmHotkey && (int)msg.wParam == hotkeyId)
                {
                    triggerReason = "panic_hotkey";
                    break;
                }

                Native.TranslateMessage(ref msg);
                Native.DispatchMessageW(ref msg);

                if (File.Exists(disarmFile))
                {
                    SelfResizeVerifier.WriteJsonAtomic(resultFile, new DisplayWatchdogResult(
                        "DISARMED", "disarmed", DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                        null, null, null, [], null));
                    return 0;
                }

                if (!coordAliveAtStart || (coordHandle != 0 && Native.WaitForSingleObject(coordHandle, 0) == Native.WaitObject0))
                {
                    triggerReason = "coordinator_terminated";
                    break;
                }

                if (sw.ElapsedMilliseconds >= snapshot.TimeoutMs)
                {
                    triggerReason = "timeout";
                    break;
                }
            }

            var result = VerifyAndRestoreDisplay(snapshot, triggerReason, hotkeyCombo, hotkeyRegistered);
            SelfResizeVerifier.WriteJsonAtomic(resultFile, result);
            return result.Status == "RESTORED" ? 0 : 2;
        }
        finally
        {
            if (hotkeyHwnd != 0)
            {
                Native.KillTimer(hotkeyHwnd, 1);
                if (hotkeyRegistered) Native.UnregisterHotKey(hotkeyHwnd, hotkeyId);
                Native.DestroyWindow(hotkeyHwnd);
            }
            if (coordHandle != 0) Native.CloseHandle(coordHandle);
        }
    }

    internal static nint HotkeyWndProc(nint hwnd, uint msg, nint wParam, nint lParam)
    {
        if (msg == Native.WmDestroy)
        {
            Native.PostQuitMessage(0);
            return 0;
        }
        return Native.DefWindowProcW(hwnd, msg, wParam, lParam);
    }

    internal static (string Combo, bool Registered) RegisterPanicHotkey(nint hwnd, int hotkeyId)
    {
        uint mods = Native.ModControl | Native.ModAlt | Native.ModShift | Native.ModNoRepeat;
        (uint Vk, string Name)[] candidates =
        [
            (0x52, "Ctrl+Alt+Shift+R"),
            (0x7B, "Ctrl+Alt+Shift+F12"),
            (0x50, "Ctrl+Alt+Shift+P")
        ];

        foreach (var (vk, name) in candidates)
        {
            if (Native.RegisterHotKey(hwnd, hotkeyId, mods, vk))
                return (name, true);
            int err = Marshal.GetLastPInvokeError();
            if (err != Native.ErrorHotkeyAlreadyRegistered)
                throw new InvalidOperationException($"RegisterHotKey({name}) failed with Win32 error {err}.");
        }
        throw new InvalidOperationException("All panic hotkey candidates are already registered.");
    }

    static DisplayWatchdogResult VerifyAndRestoreDisplay(
        DisplayDurableSnapshot snapshot,
        string triggerReason,
        string hotkeyCombo,
        bool hotkeyRegistered)
    {
        string? refusal = VerifyDisplayTopology(snapshot);
        if (refusal != null)
        {
            return new DisplayWatchdogResult(
                refusal, triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                null, null, null, [], refusal);
        }

        try
        {
            ApplyTransientMode(snapshot.Environment.AdapterDeviceName, snapshot.Environment.CurrentMode);
            var a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var modeA2 = a2Preflight.CurrentMode;
            var regA2 = SelfResizeVerifier.ReadRegistryMode(snapshot.Environment.AdapterDeviceName);
            var diffs = CompareDisplayPreflights(snapshot.Environment, a2Preflight, snapshot.PreRegistryMode, regA2);
            string status = diffs.Count == 0 ? "RESTORED" : "RESTORE_FAILED";
            return new DisplayWatchdogResult(
                status, triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                modeA2, regA2, a2Preflight, diffs, diffs.Count > 0 ? string.Join("; ", diffs) : null);
        }
        catch (Exception ex)
        {
            return new DisplayWatchdogResult(
                "RESTORE_FAILED", triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                null, null, null, [], ex.Message);
        }
    }

    static string? VerifyDisplayTopology(DisplayDurableSnapshot snapshot)
    {
        try
        {
            var env = SelfResizeVerifier.CaptureAndValidatePreflight();
            if (env.SessionId != snapshot.Environment.SessionId ||
                env.IsRemoteSession != snapshot.Environment.IsRemoteSession ||
                env.CcdActivePathCount != snapshot.Environment.CcdActivePathCount ||
                env.AdapterDeviceName != snapshot.Environment.AdapterDeviceName ||
                env.MonitorDeviceId != snapshot.Environment.MonitorDeviceId ||
                env.MonitorDevicePath != snapshot.Environment.MonitorDevicePath ||
                env.CcdSourceId != snapshot.Environment.CcdSourceId ||
                env.CcdTargetId != snapshot.Environment.CcdTargetId ||
                env.AdapterIdLow != snapshot.Environment.AdapterIdLow ||
                env.AdapterIdHigh != snapshot.Environment.AdapterIdHigh)
            {
                return "REFUSED_TOPOLOGY_MISMATCH";
            }
            return null;
        }
        catch
        {
            return "REFUSED_TOPOLOGY_MISMATCH";
        }
    }

    internal static SelfResizeVerifier.ModeDto ResolveAndValidateModes(
        string deviceName,
        uint targetWidth,
        uint targetHeight,
        SelfResizeVerifier.ModeDto a1Mode)
    {
        var enumerated = new List<Native.DevMode>();
        for (int i = 0; ; i++)
        {
            var mode = Native.DevMode.Create();
            if (!Native.EnumDisplaySettings(deviceName, i, ref mode)) break;
            if (mode.dmDisplayOrientation == 0 && mode.dmBitsPerPel == 32 && mode.dmPelsWidth >= mode.dmPelsHeight)
                enumerated.Add(mode);
        }

        var targetMatches = enumerated.Where(m => m.dmPelsWidth == targetWidth && m.dmPelsHeight == targetHeight).ToList();
        if (targetMatches.Count == 0)
            throw new InvalidOperationException($"Target mode {targetWidth}x{targetHeight} (landscape 0-deg 32bpp) is not enumerated by EnumDisplaySettingsW.");

        var chosenB = targetMatches
            .OrderByDescending(m => m.dmDisplayFrequency == a1Mode.RefreshHz ? 1 : 0)
            .ThenByDescending(m => m.dmDisplayFrequency)
            .First();
        var targetDto = SelfResizeVerifier.ModeDto.From(chosenB);

        var dmB = BuildExplicitDevMode(targetDto);
        int rcB = Native.ChangeDisplaySettingsExW(deviceName, ref dmB, 0, Native.CdsTest, 0);
        if (rcB != 0)
            throw new InvalidOperationException($"CDS_TEST failed for target mode {targetWidth}x{targetHeight}@{targetDto.RefreshHz}Hz with code {rcB}.");

        bool a1Enumerated = enumerated.Any(m =>
            m.dmPelsWidth == a1Mode.Width &&
            m.dmPelsHeight == a1Mode.Height &&
            m.dmDisplayFrequency == a1Mode.RefreshHz &&
            m.dmBitsPerPel == a1Mode.BitsPerPixel &&
            m.dmDisplayOrientation == a1Mode.Orientation);
        if (!a1Enumerated)
            throw new InvalidOperationException($"Restore mode A1 {a1Mode.Width}x{a1Mode.Height}@{a1Mode.RefreshHz}Hz is not enumerated by EnumDisplaySettingsW.");

        var dmA1 = BuildExplicitDevMode(a1Mode);
        int rcA1 = Native.ChangeDisplaySettingsExW(deviceName, ref dmA1, 0, Native.CdsTest, 0);
        if (rcA1 != 0)
            throw new InvalidOperationException($"CDS_TEST failed for restore mode A1 {a1Mode.Width}x{a1Mode.Height}@{a1Mode.RefreshHz}Hz with code {rcA1}.");

        return targetDto;
    }

    static Native.DevMode BuildExplicitDevMode(SelfResizeVerifier.ModeDto mode)
    {
        var dm = Native.DevMode.Create();
        dm.dmPelsWidth = mode.Width;
        dm.dmPelsHeight = mode.Height;
        dm.dmBitsPerPel = mode.BitsPerPixel;
        dm.dmDisplayFrequency = mode.RefreshHz;
        dm.dmDisplayOrientation = mode.Orientation;
        dm.dmFields = Native.DmPelsWidth | Native.DmPelsHeight | Native.DmBitsPerPel | Native.DmDisplayFrequency | Native.DmDisplayOrientation;
        return dm;
    }

    internal static void ApplyTransientMode(string deviceName, SelfResizeVerifier.ModeDto mode)
    {
        var dm = BuildExplicitDevMode(mode);
        int rc = Native.ChangeDisplaySettingsExW(deviceName, ref dm, 0, 0, 0);
        if (rc != 0)
            throw new InvalidOperationException($"ChangeDisplaySettingsExW({mode.Width}x{mode.Height}@{mode.RefreshHz}Hz, flags=0) failed with code {rc}.");
        Thread.Sleep(350);
    }

    internal static void EnsureRestoredToA1(string deviceName, SelfResizeVerifier.ModeDto a1Mode)
    {
        try
        {
            var current = SelfResizeVerifier.ReadCurrentMode(deviceName);
            if (current != a1Mode)
                ApplyTransientMode(deviceName, a1Mode);
        }
        catch { }
    }

    internal static List<string> CompareDisplayPreflights(
        SelfResizeVerifier.EnvironmentPreflight a1,
        SelfResizeVerifier.EnvironmentPreflight a2,
        SelfResizeVerifier.ModeDto regA1,
        SelfResizeVerifier.ModeDto regA2)
    {
        var diffs = new List<string>();
        if (a1.SessionId != a2.SessionId) diffs.Add($"sessionId: {a1.SessionId} != {a2.SessionId}");
        if (a1.ActiveConsoleSessionId != a2.ActiveConsoleSessionId) diffs.Add($"activeConsoleSessionId: {a1.ActiveConsoleSessionId} != {a2.ActiveConsoleSessionId}");
        if (a1.IsRemoteSession != a2.IsRemoteSession) diffs.Add($"isRemoteSession: {a1.IsRemoteSession} != {a2.IsRemoteSession}");
        if (a1.IsPerMonitorV2 != a2.IsPerMonitorV2) diffs.Add($"isPerMonitorV2: {a1.IsPerMonitorV2} != {a2.IsPerMonitorV2}");
        if (a1.CallerDpiAwareness != a2.CallerDpiAwareness) diffs.Add($"callerDpiAwareness: {a1.CallerDpiAwareness} != {a2.CallerDpiAwareness}");
        if (a1.ActiveGdiSourceCount != a2.ActiveGdiSourceCount) diffs.Add($"activeGdiSourceCount: {a1.ActiveGdiSourceCount} != {a2.ActiveGdiSourceCount}");
        if (a1.AttachedMonitorCount != a2.AttachedMonitorCount) diffs.Add($"attachedMonitorCount: {a1.AttachedMonitorCount} != {a2.AttachedMonitorCount}");
        if (a1.AdapterDeviceName != a2.AdapterDeviceName) diffs.Add($"adapterDeviceName: {a1.AdapterDeviceName} != {a2.AdapterDeviceName}");
        if (a1.MonitorDeviceId != a2.MonitorDeviceId) diffs.Add($"monitorDeviceId: {a1.MonitorDeviceId} != {a2.MonitorDeviceId}");
        if (a1.CcdActivePathCount != a2.CcdActivePathCount) diffs.Add($"ccdActivePathCount: {a1.CcdActivePathCount} != {a2.CcdActivePathCount}");
        if (a1.CcdSourceId != a2.CcdSourceId) diffs.Add($"ccdSourceId: {a1.CcdSourceId} != {a2.CcdSourceId}");
        if (a1.CcdTargetId != a2.CcdTargetId) diffs.Add($"ccdTargetId: {a1.CcdTargetId} != {a2.CcdTargetId}");
        if (a1.AdapterIdLow != a2.AdapterIdLow || a1.AdapterIdHigh != a2.AdapterIdHigh) diffs.Add("adapterId mismatch");
        if (a1.CurrentMode != a2.CurrentMode) diffs.Add($"currentMode: {a1.CurrentMode} != {a2.CurrentMode}");
        if (regA1 != regA2) diffs.Add($"registryMode: {regA1} != {regA2}");
        return diffs;
    }

    static Process SpawnDisplayWatchdog(string snapshotPath, string readyFile, string resultFile, string disarmFile) =>
        SelfResizeVerifier.StartSelfProcess(
            "--internal-display-watchdog",
            "--snapshot", snapshotPath,
            "--ready-file", readyFile,
            "--result-file", resultFile,
            "--disarm-file", disarmFile);
}
