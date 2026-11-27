using System.Diagnostics;
using System.IO;
using System.Reflection;

static class AppLogger
{
    const long MaxLogBytes = 256 * 1024;
    static readonly object Sync = new();

    internal static string AppVersion { get; } = ResolveVersion();

    internal static bool IsFixtureMode =>
#if VIEWPORT_FIXTURE
        true;
#else
        !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PTVIEWSCALE_FIXTURE"));
#endif

    internal static string LogDirectory => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
        "PTViewScale",
        "logs");

    internal static string LogFilePath => Path.Combine(
        LogDirectory,
        IsFixtureMode ? "ptviewscale.fixture.log" : "ptviewscale.log");

    static string ResolveVersion()
    {
        var info = Assembly.GetExecutingAssembly()
            .GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion;
        if (!string.IsNullOrWhiteSpace(info))
        {
            int plus = info.IndexOf('+');
            return plus > 0 ? info[..plus] : info;
        }
        return Assembly.GetExecutingAssembly().GetName().Version?.ToString(3) ?? "1.0.0";
    }

    internal static void Info(string message) => Write("INFO", message);
    internal static void Warn(string message) => Write("WARN", message);

    internal static void Error(string message, Exception? ex = null) =>
        Write("ERROR", ex == null ? message : $"{message} ({ex.GetType().Name}: {ex.Message})");

    internal static void OpenLogFolder()
    {
        try
        {
            Directory.CreateDirectory(LogDirectory);
            Process.Start(new ProcessStartInfo("explorer.exe", LogDirectory) { UseShellExecute = true });
        }
        catch (Exception ex)
        {
            Error("Failed to open log folder", ex);
        }
    }

    static void Write(string level, string message)
    {
        if (string.IsNullOrWhiteSpace(message)) return;
        try
        {
            string clean = message.Replace('\r', ' ').Replace('\n', ' ').Trim();
            string line = $"[{DateTime.Now:yyyy-MM-dd HH:mm:ss}] [{level}] {clean}{Environment.NewLine}";
            lock (Sync)
            {
                Directory.CreateDirectory(LogDirectory);
                string path = LogFilePath;
                if (File.Exists(path) && new FileInfo(path).Length >= MaxLogBytes)
                {
                    string archive = Path.ChangeExtension(path, ".1.log");
                    File.Move(path, archive, overwrite: true);
                }
                File.AppendAllText(path, line);
            }
        }
        catch { }
    }
}
