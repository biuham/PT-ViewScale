namespace PTViewScale.FocusMode;

using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using PTViewScale.WindowInspection;

internal sealed class CursorRecoveryWatchdog : IDisposable
{
    public const string WatchdogArgument = "--cursor-watchdog";

    const int SmXVirtualScreen = 76;
    const int SmYVirtualScreen = 77;
    const int SmCxVirtualScreen = 78;
    const int SmCyVirtualScreen = 79;

    [DllImport("user32.dll")]
    static extern int GetSystemMetrics(int nIndex);

    readonly object _sync = new();
    Process? _process;
    string? _sessionToken;
    Action<string>? _onUnexpectedExit;
    bool _disarmed;
    bool _disposed;

    internal bool IsRunning
    {
        get
        {
            lock (_sync)
            {
                return _process is { HasExited: false };
            }
        }
    }

    internal bool StartAndArm(
        string sessionToken,
        ScreenRect targetRect,
        Action<string> onUnexpectedExit,
        int handshakeTimeoutMs = 2000)
    {
        if (string.IsNullOrWhiteSpace(sessionToken) || !targetRect.IsValid)
            return false;

        string? exePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(exePath) || !File.Exists(exePath))
        {
            AppLogger.Warn("CursorRecoveryWatchdog: Environment.ProcessPath is unavailable.");
            return false;
        }

        uint mainPid = (uint)Environment.ProcessId;
        string? startTimeUtc = Native.TryGetProcessStartTimeUtc(mainPid);
        if (string.IsNullOrWhiteSpace(startTimeUtc))
        {
            AppLogger.Warn("CursorRecoveryWatchdog: Unable to read main process start time.");
            return false;
        }

        Process? child = null;
        try
        {
            var psi = new ProcessStartInfo(exePath, WatchdogArgument)
            {
                UseShellExecute = false,
                CreateNoWindow = true,
                RedirectStandardInput = true,
                RedirectStandardOutput = true,
                RedirectStandardError = false
            };

            child = Process.Start(psi);
            if (child is null)
                return false;

            child.EnableRaisingEvents = true;

            string armLine = string.Create(
                CultureInfo.InvariantCulture,
                $"ARM {sessionToken} {mainPid} {startTimeUtc} {targetRect.Left} {targetRect.Top} {targetRect.Right} {targetRect.Bottom}");
            child.StandardInput.WriteLine(armLine);
            child.StandardInput.Flush();

            var readTask = child.StandardOutput.ReadLineAsync();
            if (!readTask.Wait(handshakeTimeoutMs))
            {
                AppLogger.Warn($"CursorRecoveryWatchdog: Handshake timed out after {handshakeTimeoutMs}ms for session {sessionToken}.");
                SafeKill(child);
                return false;
            }

            string? reply = readTask.Result;
            if (!string.Equals(reply?.Trim(), $"READY {sessionToken}", StringComparison.Ordinal))
            {
                AppLogger.Warn($"CursorRecoveryWatchdog: Unexpected handshake reply '{reply}' for session {sessionToken}.");
                SafeKill(child);
                return false;
            }

            lock (_sync)
            {
                if (_disposed)
                {
                    SafeKill(child);
                    return false;
                }

                _process = child;
                _sessionToken = sessionToken;
                _onUnexpectedExit = onUnexpectedExit;
                _disarmed = false;
                child.Exited += OnChildExited;
            }

            return true;
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"CursorRecoveryWatchdog: StartAndArm failed ({ex.Message}).");
            SafeKill(child);
            return false;
        }
    }

    internal void NotifyActive(string sessionToken, ScreenRect appliedRect)
    {
        lock (_sync)
        {
            if (_disposed || _disarmed || _process is null || _process.HasExited)
                return;
            if (!string.Equals(_sessionToken, sessionToken, StringComparison.Ordinal))
                return;

            try
            {
                string line = string.Create(
                    CultureInfo.InvariantCulture,
                    $"ACTIVE {sessionToken} {appliedRect.Left} {appliedRect.Top} {appliedRect.Right} {appliedRect.Bottom}");
                _process.StandardInput.WriteLine(line);
                _process.StandardInput.Flush();
            }
            catch (Exception ex)
            {
                AppLogger.Warn($"CursorRecoveryWatchdog: NotifyActive failed ({ex.Message}).");
            }
        }
    }

    internal void ReleaseAndStop(string sessionToken)
    {
        Process? child;
        lock (_sync)
        {
            _disarmed = true;
            child = _process;
            _process = null;
            _onUnexpectedExit = null;
            if (child is null)
                return;

            child.Exited -= OnChildExited;
        }

        try
        {
            if (!child.HasExited)
            {
                child.StandardInput.WriteLine($"RELEASE {sessionToken}");
                child.StandardInput.Flush();
                child.StandardInput.Close();
                if (!child.WaitForExit(500))
                    SafeKill(child);
            }
        }
        catch
        {
            SafeKill(child);
        }
        finally
        {
            child.Dispose();
        }
    }

    public void Dispose()
    {
        string? token;
        lock (_sync)
        {
            if (_disposed) return;
            _disposed = true;
            token = _sessionToken ?? string.Empty;
        }

        ReleaseAndStop(token);
    }

    void OnChildExited(object? sender, EventArgs e)
    {
        Action<string>? callback = null;
        string? token = null;

        lock (_sync)
        {
            if (_disarmed || _disposed)
                return;

            callback = _onUnexpectedExit;
            token = _sessionToken;
            _disarmed = true;
        }

        if (callback is not null && !string.IsNullOrEmpty(token))
            callback(token);
    }

    static void SafeKill(Process? process)
    {
        if (process is null) return;
        try
        {
            if (!process.HasExited)
                process.Kill(entireProcessTree: false);
        }
        catch { }
        finally
        {
            process.Dispose();
        }
    }

    internal static int RunWatchdog()
    {
        nint parentHandle = 0;
        try
        {
            string? armLine = Console.In.ReadLine();
            if (string.IsNullOrWhiteSpace(armLine))
                return 0;

            string[] parts = armLine.Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length != 8
                || !string.Equals(parts[0], "ARM", StringComparison.Ordinal)
                || !uint.TryParse(parts[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out uint mainPid)
                || !int.TryParse(parts[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int left)
                || !int.TryParse(parts[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int top)
                || !int.TryParse(parts[6], NumberStyles.Integer, CultureInfo.InvariantCulture, out int right)
                || !int.TryParse(parts[7], NumberStyles.Integer, CultureInfo.InvariantCulture, out int bottom))
            {
                return 1;
            }

            string sessionToken = parts[1];
            string expectedStartUtc = parts[3];
            var armedRect = new ScreenRect(left, top, right, bottom);
            if (!armedRect.IsValid)
                return 1;

            parentHandle = Native.OpenProcess(
                Native.ProcessSynchronize | Native.ProcessQueryLimitedInformation,
                false,
                mainPid);
            if (parentHandle == 0)
                return 1;

            string? actualStartUtc = Native.TryGetProcessStartTimeUtc(mainPid);
            if (!string.Equals(actualStartUtc, expectedStartUtc, StringComparison.Ordinal))
            {
                AppLogger.Warn($"CursorRecoveryWatchdog: Parent start-time mismatch for PID {mainPid}; refusing ARM.");
                return 1;
            }

            int armed = 1;
            int recovered = 0;
            var rectSync = new object();

            void RecoverIfStillArmed(string trigger)
            {
                if (Volatile.Read(ref armed) == 0)
                    return;
                if (Interlocked.Exchange(ref recovered, 1) != 0)
                    return;

                ScreenRect rectSnapshot;
                lock (rectSync)
                {
                    rectSnapshot = armedRect;
                }

                PerformCrashRecovery(rectSnapshot, sessionToken, trigger);
            }

            var waitThread = new Thread(() =>
            {
                try
                {
                    Native.WaitForSingleObject(parentHandle, uint.MaxValue);
                    RecoverIfStillArmed("parent_process_exit");
                }
                catch { }
                finally
                {
                    Environment.Exit(0);
                }
            })
            {
                IsBackground = true,
                Name = "FocusMode-Watchdog-ParentWait"
            };
            waitThread.Start();

            Console.Out.WriteLine($"READY {sessionToken}");
            Console.Out.Flush();

            while (true)
            {
                string? line = Console.In.ReadLine();
                if (line is null)
                {
                    // Stdin closed without RELEASE: wait briefly for OS process termination to settle, then recover if still armed.
                    Native.WaitForSingleObject(parentHandle, 500);
                    RecoverIfStillArmed("stdin_eof");
                    return 0;
                }

                string[] cmd = line.Split(' ', StringSplitOptions.RemoveEmptyEntries);
                if (cmd.Length >= 2 && string.Equals(cmd[0], "RELEASE", StringComparison.Ordinal)
                    && string.Equals(cmd[1], sessionToken, StringComparison.Ordinal))
                {
                    Volatile.Write(ref armed, 0);
                    Console.Out.WriteLine($"RELEASED {sessionToken}");
                    Console.Out.Flush();
                    return 0;
                }

                if (cmd.Length == 6 && string.Equals(cmd[0], "ACTIVE", StringComparison.Ordinal)
                    && string.Equals(cmd[1], sessionToken, StringComparison.Ordinal)
                    && int.TryParse(cmd[2], NumberStyles.Integer, CultureInfo.InvariantCulture, out int al)
                    && int.TryParse(cmd[3], NumberStyles.Integer, CultureInfo.InvariantCulture, out int at)
                    && int.TryParse(cmd[4], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ar)
                    && int.TryParse(cmd[5], NumberStyles.Integer, CultureInfo.InvariantCulture, out int ab))
                {
                    var activeRect = new ScreenRect(al, at, ar, ab);
                    if (activeRect.IsValid)
                    {
                        lock (rectSync)
                        {
                            armedRect = activeRect;
                        }
                    }
                }
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error("CursorRecoveryWatchdog crashed", ex);
            return 1;
        }
        finally
        {
            if (parentHandle != 0)
                Native.CloseHandle(parentHandle);
        }
    }

    static void PerformCrashRecovery(ScreenRect sessionRect, string sessionToken, string trigger)
    {
        var backend = new Win32CursorConfinementBackend();
        ScreenRect? currentClip = backend.GetCurrentClip();
        ScreenRect virtualDesktop = GetVirtualDesktopBounds();

        if (currentClip is not { IsValid: true } clip)
        {
            AppLogger.Info($"CursorRecoveryWatchdog ({trigger}): No active clip readable for session {sessionToken}; exiting.");
            return;
        }

        bool isConfined = virtualDesktop.IsValid && (
            clip.Left > virtualDesktop.Left + CursorConfinementService.ClipTolerancePx
            || clip.Top > virtualDesktop.Top + CursorConfinementService.ClipTolerancePx
            || clip.Right < virtualDesktop.Right - CursorConfinementService.ClipTolerancePx
            || clip.Bottom < virtualDesktop.Bottom - CursorConfinementService.ClipTolerancePx);

        if (!isConfined)
        {
            AppLogger.Info($"CursorRecoveryWatchdog ({trigger}): Cursor already unconfined for session {sessionToken}; exiting.");
            return;
        }

        if (!CursorConfinementService.RectsMatch(clip, sessionRect))
        {
            AppLogger.Warn($"CursorRecoveryWatchdog ({trigger}): Active clip ({clip.Left},{clip.Top})-({clip.Right},{clip.Bottom}) does not match session {sessionToken}; leaving external clip untouched.");
            return;
        }

        bool released = backend.ReleaseClip();
        AppLogger.Info($"CursorRecoveryWatchdog ({trigger}): Crash recovery release for session {sessionToken} -> {(released ? "released" : "failed")}.");
    }

    static ScreenRect GetVirtualDesktopBounds()
    {
        int x = GetSystemMetrics(SmXVirtualScreen);
        int y = GetSystemMetrics(SmYVirtualScreen);
        int w = GetSystemMetrics(SmCxVirtualScreen);
        int h = GetSystemMetrics(SmCyVirtualScreen);
        return new ScreenRect(x, y, x + w, y + h);
    }
}
