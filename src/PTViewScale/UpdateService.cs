using System.Net.Http;
using System.Text.Json;

namespace PTViewScale;

internal sealed record UpdateCheckResult(bool Success, bool UpdateAvailable, string CurrentVersion, string LatestVersion, string ReleaseUrl, string? ErrorMessage);

internal static class UpdateService
{
    const string ReleasesApiUrl = "https://api.github.com/repos/biuham/PT-ViewScale/releases/latest";
    const string ReleasesPageUrl = "https://github.com/biuham/PT-ViewScale/releases";
    static readonly HttpClient Client = CreateClient();

    static HttpClient CreateClient()
    {
        var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        client.DefaultRequestHeaders.UserAgent.ParseAdd($"PTViewScale/{AppLogger.AppVersion}");
        return client;
    }

    public static async Task<UpdateCheckResult> CheckForUpdatesAsync(string currentVersion, CancellationToken ct = default)
    {
        try
        {
            string? tag = Environment.GetEnvironmentVariable("PTVIEWSCALE_UPDATE_MOCK_TAG");
            string url = ReleasesPageUrl;
            if (string.IsNullOrWhiteSpace(tag))
            {
                using var response = await Client.GetAsync(ReleasesApiUrl, ct).ConfigureAwait(false);
                response.EnsureSuccessStatusCode();
                using var json = JsonDocument.Parse(await response.Content.ReadAsStreamAsync(ct).ConfigureAwait(false));
                tag = json.RootElement.GetProperty("tag_name").GetString();
                url = json.RootElement.GetProperty("html_url").GetString() ?? ReleasesPageUrl;
                if (!Uri.TryCreate(url, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps || !uri.Host.Equals("github.com", StringComparison.OrdinalIgnoreCase))
                    url = ReleasesPageUrl;
            }
            if (!Version.TryParse(currentVersion.Trim().TrimStart('v', 'V'), out var current) ||
                !Version.TryParse(tag?.Trim().TrimStart('v', 'V'), out var latest))
                throw new FormatException("Invalid release version.");
            current = new Version(current.Major, current.Minor, Math.Max(current.Build, 0), Math.Max(current.Revision, 0));
            latest = new Version(latest.Major, latest.Minor, Math.Max(latest.Build, 0), Math.Max(latest.Revision, 0));
            return new(true, latest > current, currentVersion, tag!, url, null);
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"Update check failed: {ex.Message}");
            return new(false, false, currentVersion, "", ReleasesPageUrl, ex.Message);
        }
    }
}
