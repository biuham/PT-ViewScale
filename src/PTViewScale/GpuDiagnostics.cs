using System.Diagnostics;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;

namespace PTViewScale;

internal enum GpuVendor { Unknown, Nvidia, Amd, Intel }
internal sealed record GpuInfo(GpuVendor Vendor, string AdapterName, bool CanOpenControlPanel);

internal static class GpuDiagnostics
{
    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct DisplayDevice
    {
        public int Size;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 32)] public string Name;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Description;
        public uint Flags;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Id;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 128)] public string Key;
    }
    [DllImport("user32.dll", CharSet = CharSet.Unicode)]
    static extern bool EnumDisplayDevicesW(string? device, uint index, ref DisplayDevice display, uint flags);

    static GpuVendor VendorOf(string name)
    {
        if (new[] { "NVIDIA", "GeForce", "RTX", "GTX", "Quadro" }.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase))) return GpuVendor.Nvidia;
        if (new[] { "AMD", "Radeon" }.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase))) return GpuVendor.Amd;
        if (new[] { "Intel", "Arc", "UHD", "Iris" }.Any(s => name.Contains(s, StringComparison.OrdinalIgnoreCase))) return GpuVendor.Intel;
        return GpuVendor.Unknown;
    }

    public static GpuInfo DetectPrimaryGpu()
    {
        string? first = null, primary = null;
        for (uint i = 0; ; i++)
        {
            var d = new DisplayDevice { Size = Marshal.SizeOf<DisplayDevice>() };
            if (!EnumDisplayDevicesW(null, i, ref d, 0)) break;
            if ((d.Flags & 1) == 0 || d.Description.Contains("Microsoft Basic", StringComparison.OrdinalIgnoreCase)) continue;
            first ??= d.Description;
            if ((d.Flags & 4) != 0) { primary = d.Description; break; }
        }
        string name = primary ?? first ?? "Unknown";
        var vendor = VendorOf(name);
        return new(vendor, name, vendor != GpuVendor.Unknown);
    }

    public static bool TryOpenGpuControlPanel(GpuVendor vendor)
    {
        string programFiles = Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles);
        string[] candidates = vendor switch
        {
            GpuVendor.Nvidia => [Path.Combine(programFiles, "NVIDIA Corporation", "Control Panel Client", "nvcplui.exe"), @"shell:AppsFolder\NVIDIACorp.NVIDIAControlPanel_56jybvy8sckqj!NVIDIACorp.NVIDIAControlPanel"],
            GpuVendor.Amd => [Path.Combine(programFiles, "AMD", "CNext", "CNext", "RadeonSoftware.exe"), "amdsoftware:"],
            GpuVendor.Intel => [@"shell:AppsFolder\AppUp.IntelGraphicsExperience_8j3eq9eme6ctt!App"],
            _ => []
        };
        foreach (string candidate in candidates)
        {
            try
            {
                if (Path.IsPathRooted(candidate) && !File.Exists(candidate)) continue;
                if (candidate.StartsWith("shell:", StringComparison.OrdinalIgnoreCase))
                    Process.Start(new ProcessStartInfo("explorer.exe", candidate) { UseShellExecute = true });
                else Process.Start(new ProcessStartInfo(candidate) { UseShellExecute = true });
                return true;
            }
            catch (Exception) { }
        }
        return false;
    }

    public static string ExportDiagnosticReport(string appVersion, IReadOnlyList<DisplayModeSession.DisplayMonitorInfo>? monitors = null)
    {
        var gpu = DetectPrimaryGpu();
        var text = new StringBuilder().AppendLine($"App Version: {appVersion}")
            .AppendLine($"OS Version: {Environment.OSVersion}")
            .AppendLine($"Process Arch: {RuntimeInformation.ProcessArchitecture}")
            .AppendLine($"GPU: {gpu.AdapterName} ({gpu.Vendor})");
        monitors ??= DisplayModeSession.ScanAllDisplays().Monitors;
        foreach (var monitor in monitors)
            text.AppendLine($"Monitor: {monitor.DeviceName} | {monitor.FriendlyName} | {monitor.CurrentWidth}x{monitor.CurrentHeight}@{monitor.CurrentHz}Hz | modes: {monitor.Modes.Length}");
        try
        {
            if (File.Exists(AppLogger.LogFilePath))
            {
                text.AppendLine("Recent log:");
                foreach (string line in File.ReadLines(AppLogger.LogFilePath).TakeLast(80)) text.AppendLine(line);
            }
        }
        catch (IOException) { text.AppendLine("Log unavailable."); }
        string contents = text.ToString();
        if (!string.IsNullOrEmpty(Environment.UserName)) contents = contents.Replace(Environment.UserName, "<USER>", StringComparison.OrdinalIgnoreCase);
        string filename = $"PTViewScale-Diagnostic-{DateTime.Now:yyyyMMdd-HHmmss}.txt";
        try { return WriteReport(AppLogger.LogDirectory, filename, contents); }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return WriteReport(Environment.GetFolderPath(Environment.SpecialFolder.DesktopDirectory), filename, contents);
        }
    }

    static string WriteReport(string directory, string filename, string contents)
    {
        Directory.CreateDirectory(directory);
        string path = Path.GetFullPath(Path.Combine(directory, filename));
        File.WriteAllText(path, contents);
        return path;
    }
}
