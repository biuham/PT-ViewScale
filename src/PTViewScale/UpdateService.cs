using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Net.Http;
using System.Security.Cryptography;
using System.Text.Json;

namespace PTViewScale;

internal sealed record UpdateCheckResult(
    bool Success,
    bool UpdateAvailable,
    string CurrentVersion,
    string LatestVersion,
    string ReleaseUrl,
    string? DownloadUrl,
    string? AssetName,
    string? SumsUrl,
    string? ErrorMessage);

internal readonly record struct UpdateDownloadProgress(long BytesReceived, long? TotalBytes);

internal static class UpdateService
{
    public const string ApplyArgument = "--apply-update";
    public const string CleanupArgument = "--cleanup-update";
    const string ReleasesApiUrl = "https://api.github.com/repos/biuham/PT-ViewScale/releases/latest";
    const string ReleasesPageUrl = "https://github.com/biuham/PT-ViewScale/releases";
    const long FrameworkDependentThresholdBytes = 20L * 1024 * 1024;
    static readonly HttpClient Client = CreateClient(TimeSpan.FromSeconds(5));
    static readonly HttpClient DownloadClient = CreateClient(TimeSpan.FromMinutes(10));

    static HttpClient CreateClient(TimeSpan timeout)
    {
        var client = new HttpClient { Timeout = timeout };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"PTViewScale/{AppLogger.AppVersion}");
        return client;
    }

    static bool IsTrustedGitHubUrl(string? url) =>
        !string.IsNullOrWhiteSpace(url) &&
        Uri.TryCreate(url, UriKind.Absolute, out var uri) &&
        uri.Scheme == Uri.UriSchemeHttps &&
        uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase);

    static bool IsCurrentExeFrameworkDependent() =>
        Environment.ProcessPath is { } path &&
        File.Exists(path) &&
        new FileInfo(path).Length < FrameworkDependentThresholdBytes;

    internal static (string? AssetName, string? DownloadUrl, string? SumsUrl) SelectReleaseAssets(JsonElement root, bool preferNet10)
    {
        if (!root.TryGetProperty("assets", out var assets) || assets.ValueKind != JsonValueKind.Array)
            return (null, null, null);

        string? selfContainedName = null, selfContainedUrl = null;
        string? net10Name = null, net10Url = null;
        string? sumsUrl = null;

        foreach (var asset in assets.EnumerateArray())
        {
            string? name = asset.TryGetProperty("name", out var n) ? n.GetString() : null;
            string? url = asset.TryGetProperty("browser_download_url", out var u) ? u.GetString() : null;
            if (string.IsNullOrWhiteSpace(name) || !IsTrustedGitHubUrl(url)) continue;

            if (name.Equals("SHA256SUMS.txt", StringComparison.OrdinalIgnoreCase))
                sumsUrl = url;
            else if (name.EndsWith("-win-x64-net10.zip", StringComparison.OrdinalIgnoreCase))
                (net10Name, net10Url) = (name, url);
            else if (name.EndsWith("-win-x64.zip", StringComparison.OrdinalIgnoreCase))
                (selfContainedName, selfContainedUrl) = (name, url);
        }

        if (preferNet10 && net10Url != null)
            return (net10Name, net10Url, sumsUrl);
        return (selfContainedName ?? net10Name, selfContainedUrl ?? net10Url, sumsUrl);
    }

    internal static string? ParseExpectedSha256(string sumsContent, string assetName)
    {
        foreach (string rawLine in sumsContent.Split(['\r', '\n'], StringSplitOptions.RemoveEmptyEntries))
        {
            string line = rawLine.Trim();
            if (line.Length < 66) continue;
            string[] parts = line.Split([' ', '\t'], StringSplitOptions.RemoveEmptyEntries);
            if (parts.Length < 2) continue;
            string hash = parts[0].Trim();
            string file = parts[^1].Trim().TrimStart('*');
            if (hash.Length == 64 && file.Equals(assetName, StringComparison.OrdinalIgnoreCase))
                return hash.ToLowerInvariant();
        }
        return null;
    }

    internal static string ComputeFileSha256(string filePath)
    {
        using var stream = File.OpenRead(filePath);
        return Convert.ToHexStringLower(SHA256.HashData(stream));
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(string currentVersion, CancellationToken ct = default)
    {
        try
        {
            string? tag = Environment.GetEnvironmentVariable("PTVIEWSCALE_UPDATE_MOCK_TAG");
            string url = ReleasesPageUrl;
            string? assetName = null, downloadUrl = null, sumsUrl = null;
            if (string.IsNullOrWhiteSpace(tag))
            {
                using var response = await Client.GetAsync(ReleasesApiUrl, ct).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false));
                tag = json.RootElement.GetProperty("tag_name").GetString();
                string? htmlUrl = json.RootElement.GetProperty("html_url").GetString();
                url = IsTrustedGitHubUrl(htmlUrl) ? htmlUrl! : ReleasesPageUrl;
                (assetName, downloadUrl, sumsUrl) = SelectReleaseAssets(json.RootElement, IsCurrentExeFrameworkDependent());
            }
            if (!Version.TryParse(currentVersion.Trim().TrimStart('v', 'V'), out var current) ||
                !Version.TryParse(tag?.Trim().TrimStart('v', 'V'), out var latest))
                throw new FormatException("Invalid release version.");
            current = new Version(current.Major, current.Minor, Math.Max(current.Build, 0), Math.Max(current.Revision, 0));
            latest = new Version(latest.Major, latest.Minor, Math.Max(latest.Build, 0), Math.Max(latest.Revision, 0));
            return new(true, latest > current, currentVersion, tag!, url, downloadUrl, assetName, sumsUrl, null);
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Update check failed: {ex.Message}");
            return new(false, false, currentVersion, "", ReleasesPageUrl, null, null, null, ex.Message);
        }
    }

    public static async Task<string> DownloadAndStageUpdateAsync(
        UpdateCheckResult update,
        IProgress<UpdateDownloadProgress>? progress = null,
        Action<string>? stageCallback = null,
        CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(update.DownloadUrl) || string.IsNullOrWhiteSpace(update.AssetName) ||
            string.IsNullOrWhiteSpace(update.SumsUrl) || !IsTrustedGitHubUrl(update.DownloadUrl) ||
            !IsTrustedGitHubUrl(update.SumsUrl))
            throw new InvalidOperationException("Release package or SHA256SUMS.txt is missing.");

        string updatesDir = Path.Combine(
            Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
            "PTViewScale", "updates");
        Directory.CreateDirectory(updatesDir);

        string zipPath = Path.Combine(updatesDir, Path.GetFileName(update.AssetName) + ".part");
        string stagedExePath = Path.Combine(updatesDir, "PTViewScale.new.exe");

        try
        {
            stageCallback?.Invoke("sums");
            string sumsText = await DownloadClient.GetStringAsync(update.SumsUrl, ct).ConfigureAwait(false);
            string expectedHash = ParseExpectedSha256(sumsText, update.AssetName)
                ?? throw new InvalidDataException($"SHA256SUMS.txt does not contain {update.AssetName}.");

            stageCallback?.Invoke("download");
            using (var response = await DownloadClient.GetAsync(update.DownloadUrl, HttpCompletionOption.ResponseHeadersRead, ct).ConfigureAwait(false))
            {
                response.EnsureSuccessStatusCode();
                long? totalBytes = response.Content.Headers.ContentLength;
                await using var input = await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false);
                await using var output = new FileStream(zipPath, FileMode.Create, FileAccess.Write, FileShare.None, 81920, useAsync: true);
                byte[] buffer = new byte[81920];
                long received = 0;
                long lastReportTick = 0;
                int read;
                while ((read = await input.ReadAsync(buffer, ct).ConfigureAwait(false)) > 0)
                {
                    await output.WriteAsync(buffer.AsMemory(0, read), ct).ConfigureAwait(false);
                    received += read;
                    long now = Environment.TickCount64;
                    if (now - lastReportTick >= 100 || (totalBytes.HasValue && received >= totalBytes.Value))
                    {
                        lastReportTick = now;
                        progress?.Report(new UpdateDownloadProgress(received, totalBytes));
                    }
                }
            }

            stageCallback?.Invoke("verify");
            string actualHash = ComputeFileSha256(zipPath);
            if (!actualHash.Equals(expectedHash, StringComparison.OrdinalIgnoreCase))
                throw new InvalidDataException($"SHA-256 mismatch (expected {expectedHash[..12]}..., got {actualHash[..12]}...).");

            stageCallback?.Invoke("extract");
            using (var archive = ZipFile.OpenRead(zipPath))
            {
                var exeEntry = archive.Entries.FirstOrDefault(e =>
                    Path.GetFileName(e.FullName).Equals("PTViewScale.exe", StringComparison.OrdinalIgnoreCase))
                    ?? throw new InvalidDataException("PTViewScale.exe not found inside release archive.");
                exeEntry.ExtractToFile(stagedExePath, overwrite: true);
            }

            TryDeleteFile(zipPath);
            return stagedExePath;
        }
        catch
        {
            TryDeleteFile(zipPath);
            throw;
        }
    }

    public static bool LaunchUpdateInstaller(string stagedExePath)
    {
        string targetExePath = Environment.ProcessPath
            ?? throw new InvalidOperationException("Cannot resolve current executable path.");
        string targetDir = Path.GetDirectoryName(targetExePath)
            ?? throw new InvalidOperationException("Cannot resolve current executable directory.");
        bool needsElevation = !CanWriteToDirectory(targetDir);

        var psi = new ProcessStartInfo(stagedExePath);
        if (needsElevation)
        {
            psi.UseShellExecute = true;
            psi.Verb = "runas";
            psi.Arguments = $"{ApplyArgument} {Environment.ProcessId} \"{targetExePath}\"";
        }
        else
        {
            psi.UseShellExecute = false;
            psi.ArgumentList.Add(ApplyArgument);
            psi.ArgumentList.Add(Environment.ProcessId.ToString());
            psi.ArgumentList.Add(targetExePath);
        }

        try
        {
            return Process.Start(psi) != null;
        }
        catch (Win32Exception ex) when (ex.NativeErrorCode == 1223)
        {
            return false; // User cancelled UAC
        }
    }

    public static int RunApplyUpdate(string[] args)
    {
        if (args.Length < 2 || !int.TryParse(args[0], out int parentPid))
            return 2;
        string targetExePath = args[1];
        bool relaunch = !args.Any(a => a.Equals("--no-relaunch", StringComparison.OrdinalIgnoreCase));
        string? stagedExePath = Environment.ProcessPath;
        if (string.IsNullOrWhiteSpace(stagedExePath) || !File.Exists(stagedExePath))
            return 3;

        if (parentPid > 0)
        {
            try
            {
                using var parent = Process.GetProcessById(parentPid);
                parent.WaitForExit(20_000);
            }
            catch { }
        }

        string backupPath = targetExePath + ".bak";
        Exception? lastError = null;
        for (int attempt = 0; attempt < 25; attempt++)
        {
            try
            {
                bool hadTarget = File.Exists(targetExePath);
                if (hadTarget)
                    File.Move(targetExePath, backupPath, overwrite: true);
                try
                {
                    File.Copy(stagedExePath, targetExePath, overwrite: true);
                }
                catch
                {
                    if (hadTarget && File.Exists(backupPath) && !File.Exists(targetExePath))
                        try { File.Move(backupPath, targetExePath, overwrite: true); } catch { }
                    throw;
                }
                TryDeleteFile(backupPath);
                lastError = null;
                break;
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                lastError = ex;
                Thread.Sleep(250);
            }
        }

        if (lastError != null)
        {
            AppLogger.Error("Apply update failed", lastError);
            return 4;
        }

        if (relaunch)
        {
            try
            {
                var relaunchPsi = new ProcessStartInfo(targetExePath) { UseShellExecute = false };
                relaunchPsi.ArgumentList.Add(CleanupArgument);
                relaunchPsi.ArgumentList.Add(stagedExePath);
                Process.Start(relaunchPsi);
            }
            catch (Exception ex)
            {
                AppLogger.Error("Relaunch after update failed", ex);
            }
        }
        return 0;
    }

    public static void ScheduleCleanupIfRequested(string[] args)
    {
        int idx = Array.FindIndex(args, a => a.Equals(CleanupArgument, StringComparison.OrdinalIgnoreCase));
        string? stagedPath = idx >= 0 && idx + 1 < args.Length ? args[idx + 1] : null;
        string? backupPath = Environment.ProcessPath is { } p ? p + ".bak" : null;
        if (stagedPath == null && (backupPath == null || !File.Exists(backupPath))) return;

        _ = Task.Run(async () =>
        {
            for (int i = 0; i < 10; i++)
            {
                await Task.Delay(500).ConfigureAwait(false);
                if (stagedPath != null) TryDeleteFile(stagedPath);
                if (backupPath != null) TryDeleteFile(backupPath);
                if ((stagedPath == null || !File.Exists(stagedPath)) &&
                    (backupPath == null || !File.Exists(backupPath)))
                    break;
            }
        });
    }

    static bool CanWriteToDirectory(string dir)
    {
        string probe = Path.Combine(dir, $".ptvs-write-{Guid.NewGuid():N}.tmp");
        try
        {
            using (File.Create(probe)) { }
            File.Delete(probe);
            return true;
        }
        catch { return false; }
    }

    static void TryDeleteFile(string path)
    {
        try { if (File.Exists(path)) File.Delete(path); }
        catch { }
    }

    public static int RunSelfCheck()
    {
        try
        {
            const string sampleJson = """
            {
              "assets": [
                { "name": "PTViewScale-v1.5.2-win-x64.zip", "browser_download_url": "https://github.com/biuham/PT-ViewScale/releases/download/v1.5.2/PTViewScale-v1.5.2-win-x64.zip" },
                { "name": "PTViewScale-v1.5.2-win-x64-net10.zip", "browser_download_url": "https://github.com/biuham/PT-ViewScale/releases/download/v1.5.2/PTViewScale-v1.5.2-win-x64-net10.zip" },
                { "name": "SHA256SUMS.txt", "browser_download_url": "https://github.com/biuham/PT-ViewScale/releases/download/v1.5.2/SHA256SUMS.txt" },
                { "name": "evil-win-x64.zip", "browser_download_url": "https://evil.example/PTViewScale-v1.5.2-win-x64.zip" }
              ]
            }
            """;
            using var doc = JsonDocument.Parse(sampleJson);
            var sc = SelectReleaseAssets(doc.RootElement, preferNet10: false);
            var n10 = SelectReleaseAssets(doc.RootElement, preferNet10: true);
            if (sc.AssetName != "PTViewScale-v1.5.2-win-x64.zip" || n10.AssetName != "PTViewScale-v1.5.2-win-x64-net10.zip" || sc.SumsUrl == null)
                throw new InvalidOperationException("Asset selection mismatch.");

            string tmpDir = Path.Combine(Path.GetTempPath(), $"ptvs-upd-test-{Guid.NewGuid():N}");
            Directory.CreateDirectory(tmpDir);
            try
            {
                string dummyFile = Path.Combine(tmpDir, "dummy.zip");
                File.WriteAllText(dummyFile, "pt-viewscale-update-test");
                string hash = ComputeFileSha256(dummyFile);
                string sums = $"{hash}  PTViewScale-v1.5.2-win-x64.zip\n{new string('0', 64)}  other.zip\n";
                if (ParseExpectedSha256(sums, "PTViewScale-v1.5.2-win-x64.zip") != hash)
                    throw new InvalidOperationException("SHA256SUMS parse mismatch.");
                if (ParseExpectedSha256(sums, "missing.zip") != null)
                    throw new InvalidOperationException("Missing asset should return null.");

                string target = Path.Combine(tmpDir, "target.exe");
                File.WriteAllText(target, "old-binary");
                int rc = RunApplyUpdate(["0", target, "--no-relaunch"]);
                if (rc != 0 || !File.Exists(target) || File.Exists(target + ".bak"))
                    throw new InvalidOperationException($"RunApplyUpdate failed (rc={rc}).");
                if (ComputeFileSha256(target) != ComputeFileSha256(Environment.ProcessPath!))
                    throw new InvalidOperationException("Overwritten target does not match staged binary.");
            }
            finally
            {
                try { Directory.Delete(tmpDir, recursive: true); } catch { }
            }

            Console.WriteLine("UPDATE_SELF_CHECK_OK");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"UPDATE_SELF_CHECK_FAIL: {ex}");
            return 1;
        }
    }
}
