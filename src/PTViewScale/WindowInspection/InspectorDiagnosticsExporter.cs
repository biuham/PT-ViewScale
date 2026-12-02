using System.Globalization;
using System.Text;
using System.Text.Json;

namespace PTViewScale.WindowInspection;

internal static class InspectorDiagnosticsExporter
{
    static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public static string BuildTextReport(
        WindowSnapshot snapshot,
        IReadOnlyList<FeatureEligibilityItem> eligibility,
        bool redactWindowTitle = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(eligibility);

        string title = redactWindowTitle
            ? "[REDACTED]"
            : (string.IsNullOrWhiteSpace(snapshot.Identity.WindowTitle) ? "(empty)" : snapshot.Identity.WindowTitle);

        var sb = new StringBuilder();
        sb.AppendLine("=== PT ViewScale — Window Inspector Diagnostics ===");
        sb.AppendLine($"App Version : {AppLogger.AppVersion}");
        sb.AppendLine($"OS Version  : {Environment.OSVersion.VersionString}");
        sb.AppendLine($"Timestamp   : {snapshot.TimestampUtc:O}");
        if (!string.IsNullOrEmpty(snapshot.InspectionErrorCode))
            sb.AppendLine($"Error Code  : {snapshot.InspectionErrorCode}");
        sb.AppendLine();

        sb.AppendLine("[Identity]");
        sb.AppendLine($"HWND        : 0x{snapshot.Identity.Hwnd:X}");
        sb.AppendLine($"Valid       : {snapshot.Identity.IsWindowValid}");
        sb.AppendLine($"Process     : {OrUnknown(snapshot.Identity.ProcessName)} (PID {snapshot.Identity.ProcessId})");
        sb.AppendLine($"WindowTitle : {title}");
        sb.AppendLine($"WindowClass : {OrUnknown(snapshot.Identity.WindowClass)}");
        sb.AppendLine($"StartTimeUtc: {snapshot.Identity.ProcessStartTimeUtc ?? "Unknown"}");
        sb.AppendLine($"GameKind    : {snapshot.Identity.DetectedGame}");
        sb.AppendLine($"Elevated    : {(snapshot.Identity.IsElevated.HasValue ? snapshot.Identity.IsElevated.Value.ToString() : "Unknown")}");
        sb.AppendLine();

        sb.AppendLine("[Window State]");
        sb.AppendLine($"Mode        : {snapshot.State.WindowMode}");
        sb.AppendLine($"Visible     : {snapshot.State.IsVisible} | Minimized: {snapshot.State.IsMinimized} | Maximized: {snapshot.State.IsMaximized}");
        sb.AppendLine($"Foreground  : {snapshot.State.IsForeground} | Topmost: {snapshot.State.IsTopmost}");
        sb.AppendLine($"Styles      : Caption={snapshot.State.HasCaption}, SysMenu={snapshot.State.HasSystemMenu}, ResizeBorder={snapshot.State.HasResizeBorder}");
        sb.AppendLine($"Cloaked     : {(snapshot.State.IsCloaked.HasValue ? snapshot.State.IsCloaked.Value.ToString() : "Unknown")}");
        sb.AppendLine();

        sb.AppendLine("[Window Geometry (Physical Screen px)]");
        sb.AppendLine($"Outer       : {FormatRect(snapshot.Geometry.OuterBounds)}");
        sb.AppendLine($"VisibleFrame: {(snapshot.Geometry.VisibleFrameBounds is { } vf ? FormatRect(vf) : "Unknown")}");
        sb.AppendLine($"ClientScreen: {FormatRect(snapshot.Geometry.ClientScreenBounds)}");
        sb.AppendLine($"ClientSize  : {snapshot.Geometry.ClientWidth} x {snapshot.Geometry.ClientHeight}");
        sb.AppendLine($"ClientAspect: {(snapshot.Geometry.ClientAspectRatio is { } ca ? ca.ToString("F4", CultureInfo.InvariantCulture) : "Unknown")}");
        sb.AppendLine($"WindowAspect: {(snapshot.Geometry.WindowAspectRatio is { } wa ? wa.ToString("F4", CultureInfo.InvariantCulture) : "Unknown")}");
        sb.AppendLine();

        sb.AppendLine("[Display & DPI]");
        sb.AppendLine($"DisplayName : {snapshot.Monitor.DisplayName ?? "Unknown"}");
        sb.AppendLine($"DeviceName  : {snapshot.Monitor.DeviceName ?? "Unknown"}");
        sb.AppendLine($"StableKey   : {snapshot.Monitor.StableKey ?? "Unknown"}");
        sb.AppendLine($"MonitorRect : {FormatRect(snapshot.Monitor.MonitorBounds)}");
        sb.AppendLine($"WorkingArea : {FormatRect(snapshot.Monitor.WorkingArea)}");
        sb.AppendLine($"Resolution  : {(snapshot.Monitor.ResolutionWidth is { } rw && snapshot.Monitor.ResolutionHeight is { } rh ? $"{rw} x {rh}" : "Unknown")}");
        sb.AppendLine($"RefreshRate : {(snapshot.Monitor.RefreshRateHz is { } hz ? $"{hz} Hz" : "Unknown")}");
        sb.AppendLine($"Primary     : {(snapshot.Monitor.IsPrimary.HasValue ? snapshot.Monitor.IsPrimary.Value.ToString() : "Unknown")}");
        sb.AppendLine($"DPI / Scale : {(snapshot.Monitor.Dpi is { } dpi && snapshot.Monitor.ScalingPercent is { } sc ? $"{dpi} ({sc}%)" : "Unknown")}");
        sb.AppendLine();

        sb.AppendLine("[Cursor & Focus Mode]");
        sb.AppendLine($"FocusState  : {snapshot.Cursor.FocusModeState}");
        sb.AppendLine($"CurrentClip : {(snapshot.Cursor.CurrentClipRect is { } cc ? FormatRect(cc) : "Unknown")}");
        sb.AppendLine($"TargetClip  : {(snapshot.Cursor.TargetClipRect is { } tc ? FormatRect(tc) : "None")}");
        sb.AppendLine($"VirtDesktop : {(snapshot.Cursor.VirtualDesktopBounds is { } vd ? FormatRect(vd) : "Unknown")}");
        sb.AppendLine($"SysConfinemt: {snapshot.Cursor.SystemConfinementDetected}");
        sb.AppendLine($"Ownership   : {snapshot.Cursor.OwnershipInferenceCode}");
        sb.AppendLine();

        sb.AppendLine("[Feature Eligibility]");
        foreach (var item in eligibility)
        {
            sb.AppendLine($"- {item.FeatureKey,-13}: {item.Status,-18} | Supported={item.IsSupportedByWindow}, CanActivate={item.CanActivateNow} | {item.ReasonCode}");
        }
        sb.AppendLine();

        if (snapshot.UnknownFields.Count > 0)
            sb.AppendLine($"UnknownFields: {string.Join(", ", snapshot.UnknownFields)}");

        return sb.ToString();
    }

    public static string BuildJsonReport(
        WindowSnapshot snapshot,
        IReadOnlyList<FeatureEligibilityItem> eligibility,
        bool redactWindowTitle = false)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(eligibility);

        var payload = new
        {
            appVersion = AppLogger.AppVersion,
            osVersion = Environment.OSVersion.VersionString,
            timestampUtc = snapshot.TimestampUtc,
            inspectionErrorCode = snapshot.InspectionErrorCode,
            identity = new
            {
                hwnd = $"0x{snapshot.Identity.Hwnd:X}",
                snapshot.Identity.ProcessId,
                snapshot.Identity.ProcessName,
                windowTitle = redactWindowTitle ? "[REDACTED]" : snapshot.Identity.WindowTitle,
                snapshot.Identity.WindowClass,
                snapshot.Identity.ProcessStartTimeUtc,
                snapshot.Identity.IsWindowValid,
                detectedGame = snapshot.Identity.DetectedGame.ToString(),
                snapshot.Identity.IsElevated
            },
            geometry = snapshot.Geometry,
            state = new
            {
                snapshot.State.IsVisible,
                snapshot.State.IsMinimized,
                snapshot.State.IsMaximized,
                snapshot.State.IsForeground,
                snapshot.State.IsTopmost,
                snapshot.State.HasCaption,
                snapshot.State.HasSystemMenu,
                snapshot.State.HasResizeBorder,
                snapshot.State.IsCloaked,
                windowMode = snapshot.State.WindowMode.ToString(),
                snapshot.State.IsFullscreenLikeUnknown
            },
            monitor = snapshot.Monitor,
            cursor = snapshot.Cursor,
            eligibility = eligibility.Select(e => new
            {
                e.FeatureKey,
                status = e.Status.ToString(),
                e.ReasonCode,
                e.IsSupportedByWindow,
                e.CanActivateNow,
                e.SuggestedActionKey
            }),
            availableFields = snapshot.AvailableFields,
            unknownFields = snapshot.UnknownFields
        };

        return JsonSerializer.Serialize(payload, JsonOptions);
    }

    static string FormatRect(ScreenRect r) =>
        r.IsValid || r.Width > 0 || r.Height > 0
            ? $"({r.Left}, {r.Top}) -> ({r.Right}, {r.Bottom}) [{r.Width}x{r.Height}]"
            : "Unknown";

    static string OrUnknown(string? value) => string.IsNullOrWhiteSpace(value) ? "Unknown" : value;
}
