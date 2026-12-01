namespace PTViewScale.MonitorPicker;

public sealed record MonitorStableId(
    string MonitorDevicePath,
    string MonitorDeviceId,
    int AdapterIdHigh,
    uint AdapterIdLow,
    uint CcdTargetId,
    string DeviceName)
{
    internal static MonitorStableId FromMonitor(DisplayModeSession.DisplayMonitorInfo m) =>
        new(
            (m.MonitorDevicePath ?? string.Empty).Trim(),
            (m.MonitorDeviceId ?? string.Empty).Trim(),
            m.AdapterIdHigh,
            m.AdapterIdLow,
            m.CcdTargetId,
            (m.DeviceName ?? string.Empty).Trim());

    public string ToStableKey() => MonitorIdentity.BuildStableKey(this);
}

internal static class MonitorIdentity
{
    const string PathPrefix = "path:";
    const string IdPrefix = "id:";
    const string CcdPrefix = "ccd:";
    const string GdiPrefix = "gdi:";

    public static string BuildStableKey(DisplayModeSession.DisplayMonitorInfo m)
    {
        ArgumentNullException.ThrowIfNull(m);
        return BuildStableKey(MonitorStableId.FromMonitor(m));
    }

    public static string BuildStableKey(MonitorStableId id)
    {
        ArgumentNullException.ThrowIfNull(id);

        if (!string.IsNullOrWhiteSpace(id.MonitorDevicePath))
            return $"{PathPrefix}{id.MonitorDevicePath.Trim()}";

        if (!string.IsNullOrWhiteSpace(id.MonitorDeviceId))
            return $"{IdPrefix}{id.MonitorDeviceId.Trim()}";

        if (id.CcdTargetId != 0 || id.AdapterIdLow != 0 || id.AdapterIdHigh != 0)
            return $"{CcdPrefix}{id.AdapterIdHigh}:{id.AdapterIdLow}:{id.CcdTargetId}";

        if (!string.IsNullOrWhiteSpace(id.DeviceName))
            return $"{GdiPrefix}{id.DeviceName.Trim()}";

        return $"{GdiPrefix}unknown";
    }

    public static DisplayModeSession.DisplayMonitorInfo? MatchMonitor(
        IReadOnlyList<DisplayModeSession.DisplayMonitorInfo> monitors,
        string? savedStableKey,
        string? legacyDeviceName)
    {
        if (monitors == null || monitors.Count == 0)
            return null;

        string? key = string.IsNullOrWhiteSpace(savedStableKey) ? null : savedStableKey.Trim();
        if (key != null)
        {
            // 1. Exact stable key match
            foreach (var m in monitors)
            {
                if (string.Equals(BuildStableKey(m), key, StringComparison.OrdinalIgnoreCase))
                    return m;
            }

            // 2. MonitorDevicePath match (handles key prefix or raw path)
            string pathCandidate = key.StartsWith(PathPrefix, StringComparison.OrdinalIgnoreCase)
                ? key[PathPrefix.Length..]
                : key;
            if (!string.IsNullOrWhiteSpace(pathCandidate))
            {
                foreach (var m in monitors)
                {
                    if (!string.IsNullOrWhiteSpace(m.MonitorDevicePath) &&
                        string.Equals(m.MonitorDevicePath.Trim(), pathCandidate, StringComparison.OrdinalIgnoreCase))
                        return m;
                }
            }

            // 3. MonitorDeviceId match
            string idCandidate = key.StartsWith(IdPrefix, StringComparison.OrdinalIgnoreCase)
                ? key[IdPrefix.Length..]
                : key;
            if (!string.IsNullOrWhiteSpace(idCandidate))
            {
                foreach (var m in monitors)
                {
                    if (!string.IsNullOrWhiteSpace(m.MonitorDeviceId) &&
                        string.Equals(m.MonitorDeviceId.Trim(), idCandidate, StringComparison.OrdinalIgnoreCase))
                        return m;
                }
            }

            // 4. CCD adapter + target fallback
            if (key.StartsWith(CcdPrefix, StringComparison.OrdinalIgnoreCase))
            {
                foreach (var m in monitors)
                {
                    string ccdKey = $"{CcdPrefix}{m.AdapterIdHigh}:{m.AdapterIdLow}:{m.CcdTargetId}";
                    if (string.Equals(ccdKey, key, StringComparison.OrdinalIgnoreCase))
                        return m;
                }
            }

            // 5. GDI device name encoded in stable key
            if (key.StartsWith(GdiPrefix, StringComparison.OrdinalIgnoreCase))
            {
                string gdiCandidate = key[GdiPrefix.Length..];
                if (!string.IsNullOrWhiteSpace(gdiCandidate))
                {
                    foreach (var m in monitors)
                    {
                        if (string.Equals(m.DeviceName, gdiCandidate, StringComparison.OrdinalIgnoreCase))
                            return m;
                    }
                }
            }
        }

        // 6. Legacy v1.3.0 ValDeviceName fallback
        if (!string.IsNullOrWhiteSpace(legacyDeviceName))
        {
            string legacy = legacyDeviceName.Trim();
            foreach (var m in monitors)
            {
                if (string.Equals(m.DeviceName, legacy, StringComparison.OrdinalIgnoreCase))
                    return m;
            }
        }

        return null;
    }
}
