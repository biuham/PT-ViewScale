using System.Diagnostics;
using System.Globalization;
using System.Runtime.InteropServices;
using System.Text.Json;

static class FrameHoldVerifier
{
    const int VkRButton = 0x02;
    const string HungFixtureClassName = "PTViewScale.POC.HungFixture";
    static Native.WndProcDelegate? _hungWndProcKeepAlive;

    public sealed record TestCaseResult(string Id, bool Passed, string Detail);

    public static int RunHungFixture(string[] args)
    {
        nint hInstance = Native.GetModuleHandleW(null);
        _hungWndProcKeepAlive = (h, m, w, l) => Native.DefWindowProcW(h, m, w, l);
        var wc = new Native.WndClassEx
        {
            cbSize = (uint)Marshal.SizeOf<Native.WndClassEx>(),
            lpfnWndProc = Marshal.GetFunctionPointerForDelegate(_hungWndProcKeepAlive),
            hInstance = hInstance,
            hbrBackground = 6,
            lpszClassName = HungFixtureClassName
        };
        if (Native.RegisterClassExW(ref wc) == 0)
            throw Native.Failure("RegisterClassExW failed");

        nint hwnd = Native.CreateWindowExW(
            0,
            HungFixtureClassName,
            "PTViewScale-Hung-Fixture",
            Native.WsOverlappedWindow | Native.WsVisible,
            120, 120, 480, 320,
            0, 0, hInstance, 0);
        if (hwnd == 0)
            throw Native.Failure("CreateWindowExW failed");

        Native.ShowWindow(hwnd, Native.SwShowNormal);
        Native.UpdateWindow(hwnd);
        Console.Out.WriteLine(JsonSerializer.Serialize(new { hwnd = $"0x{hwnd:X}", pid = (uint)Environment.ProcessId }));
        Console.Out.Flush();

        // Intentionally stop pumping messages so SendMessageTimeoutW(WM_NULL) times out.
        Thread.Sleep(30000);
        return 0;
    }

    public static object RunVerify(string[] args)
    {
        string appExe = ResolveAppExe(args);
        string pocExe = Environment.ProcessPath!;
        var children = new List<Process>();

        try
        {
            var f1 = StartFixture(pocExe, 900, 600, 100, 100, children);
            var f2 = StartFixture(pocExe, 640, 420, 1050, 120, children);
            var f3 = StartFixture(pocExe, 520, 360, 1050, 560, children);
            var hung = StartHungFixture(pocExe, children);

            var suiteResults = RunAppSuite(appExe, f1, f2, f3, hung);
            var fh18 = RunWatchdogCrashProof(appExe, f1);
            suiteResults.Add(fh18);

            int passed = suiteResults.Count(r => r.Passed);
            int failed = suiteResults.Count - passed;
            var summary = new
            {
                appExe,
                total = suiteResults.Count,
                passed,
                failed,
                results = suiteResults
            };
            if (failed > 0)
            {
                Console.WriteLine(JsonSerializer.Serialize(summary));
                throw new InvalidOperationException($"FrameHold verification failed ({failed}/{suiteResults.Count} failed).");
            }
            return summary;
        }
        finally
        {
            foreach (var p in children)
            {
                try
                {
                    if (!p.HasExited) p.Kill(entireProcessTree: true);
                }
                catch { }
                finally { p.Dispose(); }
            }
        }
    }

    static List<TestCaseResult> RunAppSuite(
        string appExe,
        (nint Hwnd, uint Pid) f1,
        (nint Hwnd, uint Pid) f2,
        (nint Hwnd, uint Pid) f3,
        (nint Hwnd, uint Pid) hung)
    {
        var psi = new ProcessStartInfo(appExe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.Environment["PTVIEWSCALE_FIXTURE"] = "1";
        psi.ArgumentList.Add("--frame-hold-verify");
        psi.ArgumentList.Add("--run-suite");
        psi.ArgumentList.Add(f1.Hwnd.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(f1.Pid.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(f2.Hwnd.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(f2.Pid.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(f3.Hwnd.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(f3.Pid.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(hung.Hwnd.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add(hung.Pid.ToString(CultureInfo.InvariantCulture));

        using var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start PTViewScale.exe");
        string stdout = proc.StandardOutput.ReadToEnd();
        string stderr = proc.StandardError.ReadToEnd();
        if (!proc.WaitForExit(45000))
        {
            proc.Kill(entireProcessTree: true);
            throw new TimeoutException("PTViewScale --frame-hold-verify --run-suite timed out.");
        }

        string? jsonLine = stdout
            .Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries)
            .LastOrDefault(l => l.TrimStart().StartsWith('['));
        if (jsonLine == null)
            throw new InvalidOperationException($"No JSON suite output from PTViewScale.exe (exit={proc.ExitCode}, stderr={stderr}).");

        return JsonSerializer.Deserialize<List<TestCaseResult>>(jsonLine)
            ?? throw new InvalidOperationException("Failed to deserialize suite results.");
    }

    static TestCaseResult RunWatchdogCrashProof(string appExe, (nint Hwnd, uint Pid) f1)
    {
        try
        {
            // Part A: Active hold -> kill parent -> watchdog releases VK_RBUTTON, game stays alive
            SetForegroundWindow(f1.Hwnd);
            Thread.Sleep(80);

            string logPath = Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "PTViewScale", "logs", "ptviewscale.fixture.log");
            long logLenBeforeA = File.Exists(logPath) ? new FileInfo(logPath).Length : 0;

            var psi = new ProcessStartInfo(appExe)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psi.Environment["PTVIEWSCALE_FIXTURE"] = "1";
            psi.ArgumentList.Add("--frame-hold-verify");
            psi.ArgumentList.Add("--hold-and-crash");
            psi.ArgumentList.Add(f1.Hwnd.ToString(CultureInfo.InvariantCulture));
            psi.ArgumentList.Add(f1.Pid.ToString(CultureInfo.InvariantCulture));

            using var parent = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start crash parent.");
            string? line = parent.StandardOutput.ReadLine();
            if (line != "HOLDING")
            {
                string err = parent.StandardError.ReadToEnd();
                if (!parent.HasExited) parent.Kill(entireProcessTree: true);
                return new TestCaseResult("FH-18", false, $"Expected HOLDING, got '{line}' (err={err})");
            }

            bool rDownBeforeKill = (GetAsyncKeyState(VkRButton) & 0x8000) != 0;
            parent.Kill(entireProcessTree: false);
            parent.WaitForExit(3000);

            bool rUpAfterKill = WaitUntil(() => (GetAsyncKeyState(VkRButton) & 0x8000) == 0, 3000);
            bool partALogged = WaitUntil(() => ReadLogTail(logPath, logLenBeforeA).Contains("watchdog released VK_RBUTTON", StringComparison.Ordinal), 2000);
            bool gameAlive = Native.IsWindow(f1.Hwnd)
                && Native.SendMessageTimeoutW(f1.Hwnd, Native.WmNull, 0, 0, Native.SmtoAbortIfHung, 500, out _) != 0;

            // Part B: Idle watchdog (no active hold) -> kill parent -> watchdog must NOT log/trigger recovery
            long logLenBeforeB = File.Exists(logPath) ? new FileInfo(logPath).Length : 0;

            var psiIdle = new ProcessStartInfo(appExe)
            {
                UseShellExecute = false,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                CreateNoWindow = true
            };
            psiIdle.Environment["PTVIEWSCALE_FIXTURE"] = "1";
            psiIdle.ArgumentList.Add("--frame-hold-verify");
            psiIdle.ArgumentList.Add("--watchdog-idle-crash");
            psiIdle.ArgumentList.Add(f1.Hwnd.ToString(CultureInfo.InvariantCulture));
            psiIdle.ArgumentList.Add(f1.Pid.ToString(CultureInfo.InvariantCulture));

            using var idleParent = Process.Start(psiIdle) ?? throw new InvalidOperationException("Failed to start idle parent.");
            string? idleLine = idleParent.StandardOutput.ReadLine();
            idleParent.Kill(entireProcessTree: false);
            idleParent.WaitForExit(3000);
            Thread.Sleep(300);

            string newLog = ReadLogTail(logPath, logLenBeforeB);
            bool idleDidNotRelease = !newLog.Contains("watchdog released VK_RBUTTON", StringComparison.Ordinal);

            bool ok = rDownBeforeKill && rUpAfterKill && partALogged && gameAlive && idleLine == "ARMED_IDLE" && idleDidNotRelease;
            return new TestCaseResult("FH-18", ok,
                $"rDownBeforeKill={rDownBeforeKill}, rUpAfterKill={rUpAfterKill}, partALogged={partALogged}, gameAlive={gameAlive}, idleDidNotRelease={idleDidNotRelease}");
        }
        catch (Exception ex)
        {
            return new TestCaseResult("FH-18", false, ex.Message);
        }
    }

    static (nint Hwnd, uint Pid) StartFixture(string pocExe, int w, int h, int x, int y, List<Process> children)
    {
        var psi = new ProcessStartInfo(pocExe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("--internal-fixture");
        psi.ArgumentList.Add("--width"); psi.ArgumentList.Add(w.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add("--height"); psi.ArgumentList.Add(h.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add("--x"); psi.ArgumentList.Add(x.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add("--y"); psi.ArgumentList.Add(y.ToString(CultureInfo.InvariantCulture));
        psi.ArgumentList.Add("--max-lifetime-ms"); psi.ArgumentList.Add("60000");

        var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start fixture.");
        children.Add(proc);
        string line = proc.StandardOutput.ReadLine() ?? throw new InvalidOperationException("Fixture exited without info.");
        var info = JsonSerializer.Deserialize<SelfResizeVerifier.FixtureInfo>(line)
            ?? throw new InvalidOperationException("Invalid fixture startup JSON.");
        return (Native.ParseHandle(info.Hwnd), info.Pid);
    }

    static (nint Hwnd, uint Pid) StartHungFixture(string pocExe, List<Process> children)
    {
        var psi = new ProcessStartInfo(pocExe)
        {
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        psi.ArgumentList.Add("--internal-hung-fixture");

        var proc = Process.Start(psi) ?? throw new InvalidOperationException("Failed to start hung fixture.");
        children.Add(proc);
        string line = proc.StandardOutput.ReadLine() ?? throw new InvalidOperationException("Hung fixture exited without info.");
        using var doc = JsonDocument.Parse(line);
        nint hwnd = Native.ParseHandle(doc.RootElement.GetProperty("hwnd").GetString()!);
        uint pid = doc.RootElement.GetProperty("pid").GetUInt32();
        return (hwnd, pid);
    }

    static string ResolveAppExe(string[] args)
    {
        for (int i = 0; i < args.Length - 1; i++)
        {
            if (args[i] == "--app-exe" && File.Exists(args[i + 1]))
                return Path.GetFullPath(args[i + 1]);
        }

        string[] candidates =
        [
            Path.Combine(AppContext.BaseDirectory, "PTViewScale.exe"),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PTViewScale", "bin", "Debug", "net10.0-windows", "PTViewScale.exe")),
            Path.GetFullPath(Path.Combine(AppContext.BaseDirectory, "..", "..", "..", "..", "PTViewScale", "bin", "Release", "net10.0-windows", "PTViewScale.exe")),
            Path.GetFullPath(Path.Combine(Environment.CurrentDirectory, "src", "PTViewScale", "bin", "Debug", "net10.0-windows", "PTViewScale.exe"))
        ];
        foreach (string c in candidates)
        {
            if (File.Exists(c)) return c;
        }
        throw new FileNotFoundException("Could not locate PTViewScale.exe. Build src/PTViewScale/PTViewScale.csproj or pass --app-exe <path>.");
    }

    static string ReadLogTail(string logPath, long offset)
    {
        if (!File.Exists(logPath)) return "";
        using var fs = new FileStream(logPath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite);
        if (fs.Length <= offset) return "";
        fs.Seek(offset, SeekOrigin.Begin);
        using var sr = new StreamReader(fs);
        return sr.ReadToEnd();
    }

    static bool WaitUntil(Func<bool> predicate, int timeoutMs)
    {
        var sw = Stopwatch.StartNew();
        while (sw.ElapsedMilliseconds < timeoutMs)
        {
            if (predicate()) return true;
            Thread.Sleep(40);
        }
        return predicate();
    }

    [DllImport("user32.dll")] static extern bool SetForegroundWindow(nint hwnd);
    [DllImport("user32.dll")] static extern short GetAsyncKeyState(int vKey);
}
