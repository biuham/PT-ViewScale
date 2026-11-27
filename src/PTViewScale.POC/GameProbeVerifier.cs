using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

static class GameProbeVerifier
{
    const string HotkeyWindowClassName = "PTViewScale.POC.ProbeHotkeyWindow";
    static Native.WndProcDelegate? _hotkeyWndProcKeepAlive;

    public sealed record ProbeDurableSnapshot(
        int SchemaVersion,
        string CreatedUtc,
        string Mode,
        int TimeoutMs,
        SelfResizeVerifier.EnvironmentPreflight Environment,
        SelfResizeVerifier.ModeDto PreRegistryMode,
        SelfResizeVerifier.WindowSnapshot WindowA1,
        SelfResizeVerifier.ProcessIdentity Coordinator,
        int TargetWidth,
        int TargetHeight,
        SelfResizeVerifier.ModeDto? TargetDisplayMode);

    public sealed record ProbeWatchdogResult(
        string Status,
        string TriggerReason,
        string TimestampUtc,
        string HotkeyCombo,
        bool HotkeyRegistered,
        SelfResizeVerifier.WindowSnapshot? WindowA2,
        SelfResizeVerifier.ModeDto? ModeA2,
        SelfResizeVerifier.ModeDto? RegistryModeA2,
        List<string> Diffs,
        string? Error);

    public static object RunProbeWindow(string[] args)
    {
        string? hwndArg = null;
        uint? pidArg = null;
        string? startTimeArg = null;
        string? classNameArg = null;
        string? modeArg = null;
        int? widthArg = null;
        int? heightArg = null;
        string? artifactDir = null;
        int timeoutMs = 15000;
        int settleMs = 2500;

        for (int i = 0; i < args.Length; i++)
        {
            switch (args[i])
            {
                case "--hwnd" when i + 1 < args.Length:
                    hwndArg = args[++i];
                    break;
                case "--pid" when i + 1 < args.Length && uint.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out uint p) && p > 0:
                    pidArg = p;
                    break;
                case "--start-time-utc" when i + 1 < args.Length:
                    startTimeArg = args[++i];
                    break;
                case "--class-name" when i + 1 < args.Length:
                    classNameArg = args[++i];
                    break;
                case "--mode" when i + 1 < args.Length:
                    modeArg = args[++i].ToLowerInvariant();
                    break;
                case "--width" when i + 1 < args.Length && int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out int w) && w >= 200:
                    widthArg = w;
                    break;
                case "--height" when i + 1 < args.Length && int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out int h) && h >= 200:
                    heightArg = h;
                    break;
                case "--artifact-dir" when i + 1 < args.Length:
                    artifactDir = args[++i];
                    break;
                case "--timeout-ms" when i + 1 < args.Length && int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out int t) && t >= 200:
                    timeoutMs = t;
                    break;
                case "--settle-ms" when i + 1 < args.Length && int.TryParse(args[++i], NumberStyles.None, CultureInfo.InvariantCulture, out int s) && s >= 0:
                    settleMs = s;
                    break;
                default:
                    throw new ArgumentException($"Unknown or invalid argument: {args[i]}");
            }
        }

        if (string.IsNullOrWhiteSpace(hwndArg) ||
            pidArg is null ||
            string.IsNullOrWhiteSpace(startTimeArg) ||
            string.IsNullOrWhiteSpace(classNameArg) ||
            string.IsNullOrWhiteSpace(modeArg) ||
            widthArg is null ||
            heightArg is null ||
            string.IsNullOrWhiteSpace(artifactDir))
        {
            throw new ArgumentException("Missing required arguments: --hwnd, --pid, --start-time-utc, --class-name, --mode, --width, --height, --artifact-dir are all required.");
        }

        if (modeArg is not ("resize" or "borderless" or "display"))
            throw new ArgumentException("Invalid --mode; expected resize | borderless | display.");

        int targetWidth = widthArg.Value;
        int targetHeight = heightArg.Value;
        if (targetWidth < targetHeight)
            throw new ArgumentException($"Target resolution {targetWidth}x{targetHeight} must be landscape (width >= height).");

        nint hwnd = Native.ParseHandle(hwndArg);
        uint expectedPid = pidArg.Value;

        if (!Native.IsWindow(hwnd))
            throw new InvalidOperationException($"Target HWND {hwndArg} does not exist.");
        if (Native.IsIconic(hwnd))
            throw new InvalidOperationException($"Target HWND {hwndArg} is minimized (IsIconic == true); refusing probe.");
        if (!Native.IsWindowVisible(hwnd))
            throw new InvalidOperationException($"Target HWND {hwndArg} is not visible; refusing probe.");

        string liveClass = Native.GetWindowClassName(hwnd);
        if (liveClass != classNameArg)
            throw new InvalidOperationException($"Class mismatch: expected '{classNameArg}', got '{liveClass}'.");
        if (Native.GetWindowThreadProcessId(hwnd, out uint livePid) == 0 || livePid != expectedPid)
            throw new InvalidOperationException($"PID mismatch: expected {expectedPid}, got {livePid}.");
        string? liveStart = Native.TryGetProcessStartTimeUtc(livePid);
        if (string.IsNullOrEmpty(liveStart) || liveStart != startTimeArg)
            throw new InvalidOperationException($"Process start time mismatch: expected '{startTimeArg}', got '{liveStart ?? "<null>"}'.");

        var preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
        var preRegistry = SelfResizeVerifier.ReadRegistryMode(preflight.AdapterDeviceName);
        SelfResizeVerifier.ModeDto? targetDisplayMode = modeArg == "display"
            ? DisplaySwitchVerifier.ResolveAndValidateModes(preflight.AdapterDeviceName, (uint)targetWidth, (uint)targetHeight, preflight.CurrentMode)
            : null;

        Directory.CreateDirectory(artifactDir);
        string snapshotPath = Path.Combine(artifactDir, "probe-snapshot.json");
        string readyFile = Path.Combine(artifactDir, "probe-watchdog.ready");
        string resultFile = Path.Combine(artifactDir, "probe-watchdog-result.json");
        string disarmFile = Path.Combine(artifactDir, "probe-watchdog.disarm");
        string a1Png = Path.Combine(artifactDir, "A1.png");
        string bPng = Path.Combine(artifactDir, "B.png");
        string a2Png = Path.Combine(artifactDir, "A2.png");

        var a1 = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, expectedPid, startTimeArg, preflight, classNameArg, throwOnCoordMismatch: false);
        PngCapture.CaptureClientPng(hwnd, a1Png);

        var coordId = new SelfResizeVerifier.ProcessIdentity(
            (uint)Environment.ProcessId,
            Native.TryGetProcessStartTimeUtc((uint)Environment.ProcessId) ?? throw new InvalidOperationException("Cannot read coordinator start time."));
        var snapshot = new ProbeDurableSnapshot(
            1, DateTime.UtcNow.ToString("O"), modeArg, timeoutMs, preflight, preRegistry, a1, coordId,
            targetWidth, targetHeight, targetDisplayMode);
        SelfResizeVerifier.WriteJsonAtomic(snapshotPath, snapshot);

        Process? watchdog = null;
        bool mutated = false;
        try
        {
            watchdog = SelfResizeVerifier.StartSelfProcess(
                "--internal-probe-watchdog",
                "--snapshot", snapshotPath,
                "--ready-file", readyFile,
                "--result-file", resultFile,
                "--disarm-file", disarmFile);
            SelfResizeVerifier.WaitForWatchdogReady(watchdog, readyFile, 10000);

            mutated = true;
            if (modeArg == "resize")
                ApplyCenteredResize(hwnd, a1, targetWidth, targetHeight);
            else if (modeArg == "borderless")
                ApplyCenteredBorderless(hwnd, a1, targetWidth, targetHeight);
            else
                DisplaySwitchVerifier.ApplyTransientMode(preflight.AdapterDeviceName, targetDisplayMode!);

            if (settleMs > 0) Thread.Sleep(settleMs);
            SelfResizeVerifier.FlushWindowMessages(hwnd);

            var bPreflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var b = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, expectedPid, startTimeArg, bPreflight, classNameArg, throwOnCoordMismatch: false);
            var modeB = bPreflight.CurrentMode;
            var registryB = SelfResizeVerifier.ReadRegistryMode(preflight.AdapterDeviceName);
            PngCapture.CaptureClientPng(hwnd, bPng);

            string mechanismResult = modeArg switch
            {
                "display" => modeB.Width == targetWidth && modeB.Height == targetHeight && registryB == preRegistry
                    ? "APPLIED_DISPLAY"
                    : "CLAMPED_OR_REJECTED",
                "resize" => b.Client.Width == targetWidth && b.Client.Height == targetHeight && b.Style == a1.Style && b.ExStyle == a1.ExStyle
                    ? "APPLIED_EXACT"
                    : "CLAMPED_OR_REJECTED",
                _ => b.Client.Width == targetWidth && b.Client.Height == targetHeight &&
                     (b.Style & SelfResizeVerifier.StripBorderlessStyle) == 0 &&
                     (b.ExStyle & SelfResizeVerifier.StripBorderlessExStyle) == 0
                    ? "APPLIED_EXACT"
                    : "CLAMPED_OR_REJECTED"
            };

            if (modeArg == "display")
                DisplaySwitchVerifier.ApplyTransientMode(preflight.AdapterDeviceName, preflight.CurrentMode);
            else
                RestoreWindowWithFallback(hwnd, a1);

            Thread.Sleep(1000);
            SelfResizeVerifier.FlushWindowMessages(hwnd);

            var a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var a2 = SelfResizeVerifier.CaptureWindowSnapshot(hwnd, expectedPid, startTimeArg, a2Preflight, classNameArg, throwOnCoordMismatch: false);
            var modeA2 = a2Preflight.CurrentMode;
            var registryA2 = SelfResizeVerifier.ReadRegistryMode(preflight.AdapterDeviceName);
            PngCapture.CaptureClientPng(hwnd, a2Png);

            var diffs = CombineDiffs(a1, a2, preflight, a2Preflight, preRegistry, registryA2);

            File.WriteAllText(disarmFile, DateTime.UtcNow.ToString("O"));
            if (!watchdog.WaitForExit(5000))
            {
                watchdog.Kill();
                throw new TimeoutException("Probe watchdog did not exit after disarm.");
            }
            var wdResult = SelfResizeVerifier.ReadJson<ProbeWatchdogResult>(resultFile);

            bool pngsOk = File.Exists(a1Png) && new FileInfo(a1Png).Length > 0 &&
                          File.Exists(bPng) && new FileInfo(bPng).Length > 0 &&
                          File.Exists(a2Png) && new FileInfo(a2Png).Length > 0;
            bool passed = diffs.Count == 0 && wdResult?.Status == "DISARMED" && pngsOk;

            var report = new
            {
                status = passed ? "PASS" : "FAIL",
                mode = modeArg,
                requestedWidth = targetWidth,
                requestedHeight = targetHeight,
                mechanismResult,
                a1,
                b,
                a2,
                modeA1 = preflight.CurrentMode,
                modeB,
                modeA2,
                preRegistryMode = preRegistry,
                registryB,
                registryA2,
                diffs,
                pngs = new { a1 = a1Png, b = bPng, a2 = a2Png },
                watchdog = wdResult
            };
            SelfResizeVerifier.WriteJsonAtomic(Path.Combine(artifactDir, "probe-report.json"), report);
            return report;
        }
        finally
        {
            SelfResizeVerifier.CleanupProcess(watchdog);
            if (mutated)
            {
                if (modeArg == "display")
                    DisplaySwitchVerifier.EnsureRestoredToA1(preflight.AdapterDeviceName, preflight.CurrentMode);
                else
                    EnsureWindowRestored(hwnd, a1);
            }
        }
    }

    public static int RunProbeWatchdog(string[] args)
    {
        string snapshotPath = SelfResizeVerifier.GetArg(args, "--snapshot");
        string readyFile = SelfResizeVerifier.GetArg(args, "--ready-file");
        string resultFile = SelfResizeVerifier.GetArg(args, "--result-file");
        string disarmFile = SelfResizeVerifier.GetArg(args, "--disarm-file");

        var snapshot = SelfResizeVerifier.ReadJson<ProbeDurableSnapshot>(snapshotPath)
            ?? throw new InvalidOperationException("Cannot read probe snapshot.");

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
            _hotkeyWndProcKeepAlive = DisplaySwitchVerifier.HotkeyWndProc;
            var wc = new Native.WndClassEx
            {
                cbSize = (uint)Marshal.SizeOf<Native.WndClassEx>(),
                lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_hotkeyWndProcKeepAlive),
                hInstance = hInstance,
                lpszClassName = HotkeyWindowClassName
            };
            if (Native.RegisterClassExW(ref wc) == 0)
                throw Native.Failure("RegisterClassExW(ProbeHotkeyWindow) failed");

            hotkeyHwnd = Native.CreateWindowExW(0, HotkeyWindowClassName, "PTViewScale-ProbeHotkey", 0, 0, 0, 0, 0, 0, 0, hInstance, 0);
            if (hotkeyHwnd == 0)
                throw Native.Failure("CreateWindowExW(ProbeHotkeyWindow) failed");

            (hotkeyCombo, hotkeyRegistered) = DisplaySwitchVerifier.RegisterPanicHotkey(hotkeyHwnd, hotkeyId);
            if (Native.SetTimer(hotkeyHwnd, 1, 25, 0) == 0)
                throw Native.Failure("SetTimer failed");

            SelfResizeVerifier.WriteJsonAtomic(readyFile, new DisplaySwitchVerifier.DisplayWatchdogReady(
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
                    SelfResizeVerifier.WriteJsonAtomic(resultFile, new ProbeWatchdogResult(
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

            var result = VerifyAndRestoreFromProbeWatchdog(snapshot, triggerReason, hotkeyCombo, hotkeyRegistered);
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

    static ProbeWatchdogResult VerifyAndRestoreFromProbeWatchdog(
        ProbeDurableSnapshot snapshot,
        string triggerReason,
        string hotkeyCombo,
        bool hotkeyRegistered)
    {
        string? refusal = VerifyProbeIdentityAndTopology(snapshot);
        if (refusal != null)
        {
            return new ProbeWatchdogResult(
                refusal, triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                null, null, null, [], refusal);
        }

        try
        {
            nint hwnd = Native.ParseHandle(snapshot.WindowA1.Hwnd);
            if (snapshot.Mode == "display")
                DisplaySwitchVerifier.ApplyTransientMode(snapshot.Environment.AdapterDeviceName, snapshot.Environment.CurrentMode);
            else
                RestoreWindowWithFallback(hwnd, snapshot.WindowA1);

            var a2Preflight = SelfResizeVerifier.CaptureAndValidatePreflight();
            var a2 = SelfResizeVerifier.CaptureWindowSnapshot(
                hwnd, snapshot.WindowA1.Pid, snapshot.WindowA1.ProcessStartTimeUtc, a2Preflight,
                snapshot.WindowA1.ClassName, throwOnCoordMismatch: false);
            var regA2 = SelfResizeVerifier.ReadRegistryMode(snapshot.Environment.AdapterDeviceName);
            var diffs = CombineDiffs(snapshot.WindowA1, a2, snapshot.Environment, a2Preflight, snapshot.PreRegistryMode, regA2);
            string status = diffs.Count == 0 ? "RESTORED" : "RESTORE_FAILED";
            return new ProbeWatchdogResult(
                status, triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                a2, a2Preflight.CurrentMode, regA2, diffs, diffs.Count > 0 ? string.Join("; ", diffs) : null);
        }
        catch (Exception ex)
        {
            return new ProbeWatchdogResult(
                "RESTORE_FAILED", triggerReason, DateTime.UtcNow.ToString("O"), hotkeyCombo, hotkeyRegistered,
                null, null, null, [], ex.Message);
        }
    }

    static string? VerifyProbeIdentityAndTopology(ProbeDurableSnapshot snapshot)
    {
        nint hwnd = Native.ParseHandle(snapshot.WindowA1.Hwnd);
        if (!Native.IsWindow(hwnd)) return "REFUSED_IDENTITY_MISMATCH";
        if (Native.GetWindowClassName(hwnd) != snapshot.WindowA1.ClassName) return "REFUSED_IDENTITY_MISMATCH";
        if (Native.GetWindowThreadProcessId(hwnd, out uint pid) == 0 || pid != snapshot.WindowA1.Pid)
            return "REFUSED_IDENTITY_MISMATCH";
        string? startTime = Native.TryGetProcessStartTimeUtc(pid);
        if (string.IsNullOrEmpty(startTime) || startTime != snapshot.WindowA1.ProcessStartTimeUtc)
            return "REFUSED_IDENTITY_MISMATCH";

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

    static void ApplyCenteredResize(nint hwnd, SelfResizeVerifier.WindowSnapshot a1, int targetClientWidth, int targetClientHeight)
    {
        var rect = new Native.Rect { Left = 0, Top = 0, Right = targetClientWidth, Bottom = targetClientHeight };
        if (!Native.AdjustWindowRectExForDpi(ref rect, (uint)a1.Style, false, (uint)a1.ExStyle, a1.Dpi))
            throw Native.Failure("AdjustWindowRectExForDpi failed");

        int outerW = rect.Right - rect.Left;
        int outerH = rect.Bottom - rect.Top;
        var (x, y) = CenterOnMonitor(hwnd, outerW, outerH);
        if (!Native.SetWindowPos(hwnd, 0, x, y, outerW, outerH, Native.SwpNoZOrder | Native.SwpNoActivate))
            throw Native.Failure("SetWindowPos failed");
    }

    internal static void ApplyCenteredBorderless(nint hwnd, SelfResizeVerifier.WindowSnapshot a1, int targetClientWidth, int targetClientHeight)
    {
        long newStyle = a1.Style & ~SelfResizeVerifier.StripBorderlessStyle;
        long newExStyle = a1.ExStyle & ~SelfResizeVerifier.StripBorderlessExStyle;
        Native.SetWindowLongPtrChecked(hwnd, -16, newStyle);
        Native.SetWindowLongPtrChecked(hwnd, -20, newExStyle);

        var rect = new Native.Rect { Left = 0, Top = 0, Right = targetClientWidth, Bottom = targetClientHeight };
        if (!Native.AdjustWindowRectExForDpi(ref rect, (uint)newStyle, false, (uint)newExStyle, a1.Dpi))
            throw Native.Failure("AdjustWindowRectExForDpi failed");

        int outerW = rect.Right - rect.Left;
        int outerH = rect.Bottom - rect.Top;
        var (x, y) = CenterOnMonitor(hwnd, outerW, outerH);
        if (!Native.SetWindowPos(hwnd, 0, x, y, outerW, outerH, Native.SwpFrameChanged | Native.SwpNoZOrder | Native.SwpNoActivate))
            throw Native.Failure("SetWindowPos failed");
    }

    static (int X, int Y) CenterOnMonitor(nint hwnd, int outerW, int outerH)
    {
        nint monitor = Native.MonitorFromWindow(hwnd, 2);
        if (monitor == 0) throw new InvalidOperationException("MonitorFromWindow returned null.");
        var monInfo = new Native.MonitorInfo { cbSize = Marshal.SizeOf<Native.MonitorInfo>() };
        if (!Native.GetMonitorInfo(monitor, ref monInfo))
            throw Native.Failure("GetMonitorInfo failed");

        int monW = monInfo.monitor.Right - monInfo.monitor.Left;
        int monH = monInfo.monitor.Bottom - monInfo.monitor.Top;
        int x = Math.Max(monInfo.monitor.Left, monInfo.monitor.Left + (monW - outerW) / 2);
        int y = Math.Max(monInfo.monitor.Top, monInfo.monitor.Top + (monH - outerH) / 2);
        return (x, y);
    }

    internal static void RestoreWindowWithFallback(nint hwnd, SelfResizeVerifier.WindowSnapshot a1)
    {
        SelfResizeVerifier.RestoreFromSnapshot(hwnd, a1);
        if (Native.GetWindowRect(hwnd, out var outer))
        {
            var outerDto = SelfResizeVerifier.RectDto.From(outer);
            if (outerDto != a1.Outer)
            {
                Native.SetWindowPos(
                    hwnd, 0, a1.Outer.Left, a1.Outer.Top, a1.Outer.Width, a1.Outer.Height,
                    Native.SwpFrameChanged | Native.SwpNoZOrder | Native.SwpNoActivate);
                SelfResizeVerifier.FlushWindowMessages(hwnd);
            }
        }
    }

    static void EnsureWindowRestored(nint hwnd, SelfResizeVerifier.WindowSnapshot a1)
    {
        try
        {
            if (!Native.IsWindow(hwnd)) return;
            long style = Native.WindowLong(hwnd, -16);
            long exStyle = Native.WindowLong(hwnd, -20);
            Native.GetWindowRect(hwnd, out var outer);
            if (style != a1.Style || exStyle != a1.ExStyle || SelfResizeVerifier.RectDto.From(outer) != a1.Outer)
                RestoreWindowWithFallback(hwnd, a1);
        }
        catch { }
    }

    static List<string> CombineDiffs(
        SelfResizeVerifier.WindowSnapshot a1,
        SelfResizeVerifier.WindowSnapshot a2,
        SelfResizeVerifier.EnvironmentPreflight envA1,
        SelfResizeVerifier.EnvironmentPreflight envA2,
        SelfResizeVerifier.ModeDto regA1,
        SelfResizeVerifier.ModeDto regA2)
    {
        var diffs = SelfResizeVerifier.CompareSnapshots(a1, a2, envA1.CurrentMode, envA2.CurrentMode);
        foreach (var d in DisplaySwitchVerifier.CompareDisplayPreflights(envA1, envA2, regA1, regA2))
        {
            if (!d.StartsWith("currentMode:", StringComparison.Ordinal))
                diffs.Add(d);
        }
        return diffs;
    }
}
