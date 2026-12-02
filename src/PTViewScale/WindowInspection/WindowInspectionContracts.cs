namespace PTViewScale.WindowInspection;

internal enum DetectedGameKind
{
    Unknown,
    PlayTogether,
    Valorant,
    CustomGame
}

internal enum WindowModeKind
{
    Unknown,
    Windowed,
    BorderlessWindow,
    BorderlessFullscreenInferred,
    FullscreenLikeUnknown,
    Maximized,
    Minimized
}

/// <summary>
/// Physical Win32 screen coordinates (never WPF DIP).
/// </summary>
internal readonly record struct ScreenRect(int Left, int Top, int Right, int Bottom)
{
    public int Width => Right - Left;
    public int Height => Bottom - Top;
    public bool IsEmpty => Width <= 0 || Height <= 0;
    public bool IsValid => Right > Left && Bottom > Top;
}

internal sealed record WindowIdentityInfo(
    nint Hwnd,
    uint ProcessId,
    string ProcessName,
    string WindowTitle,
    string WindowClass,
    string? ProcessStartTimeUtc,
    bool IsWindowValid,
    DetectedGameKind DetectedGame,
    bool? IsElevated);

internal sealed record WindowGeometryInfo(
    ScreenRect OuterBounds,
    ScreenRect? VisibleFrameBounds,
    ScreenRect ClientScreenBounds,
    int ClientWidth,
    int ClientHeight,
    double? ClientAspectRatio,
    double? WindowAspectRatio);

internal sealed record WindowStateInfo(
    bool IsVisible,
    bool IsMinimized,
    bool IsMaximized,
    bool IsForeground,
    bool IsTopmost,
    bool HasCaption,
    bool HasSystemMenu,
    bool HasResizeBorder,
    bool? IsCloaked,
    WindowModeKind WindowMode,
    bool IsFullscreenLikeUnknown);

internal sealed record MonitorSnapshotInfo(
    string? StableKey,
    string? DeviceName,
    string? DisplayName,
    ScreenRect MonitorBounds,
    ScreenRect WorkingArea,
    int? ResolutionWidth,
    int? ResolutionHeight,
    int? RefreshRateHz,
    bool? IsPrimary,
    uint? Dpi,
    int? ScalingPercent);

internal sealed record CursorSnapshotInfo(
    ScreenRect? CurrentClipRect,
    ScreenRect? VirtualDesktopBounds,
    bool SystemConfinementDetected,
    string FocusModeState,
    ScreenRect? TargetClipRect,
    string OwnershipInferenceCode);

internal sealed record WindowSnapshot(
    DateTimeOffset TimestampUtc,
    WindowIdentityInfo Identity,
    WindowGeometryInfo Geometry,
    WindowStateInfo State,
    MonitorSnapshotInfo Monitor,
    CursorSnapshotInfo Cursor,
    IReadOnlyList<string> AvailableFields,
    IReadOnlyList<string> UnknownFields,
    string? InspectionErrorCode);

internal enum FeatureEligibilityStatus
{
    Available,
    Active,
    Suspended,
    RequiresForeground,
    RequiresMiniMode,
    Unavailable,
    Unsupported
}

internal sealed record FeatureEligibilityItem(
    string FeatureKey,
    FeatureEligibilityStatus Status,
    string ReasonCode,
    bool IsSupportedByWindow,
    bool CanActivateNow,
    string? SuggestedActionKey = null);

internal sealed record FeatureEligibilityContext(
    bool IsWideViewActive,
    bool IsMiniModeActive,
    bool IsFrameHoldActive,
    bool IsDisplayTransitionActive,
    bool IsFocusModeEnabled,
    string FocusModeState,
    ScreenRect? FocusModeTargetClipRect,
    bool IsCustomSelected);

internal interface IWindowInspectionService
{
    WindowSnapshot CaptureSnapshot(
        nint hwnd,
        DetectedGameKind? gameKindHint = null,
        CursorSnapshotInfo? cursorOverride = null);

    bool VerifyTargetIdentity(
        nint hwnd,
        uint expectedPid,
        string? expectedStartTimeUtc,
        string? expectedClassName);

    ScreenRect? TryGetCurrentClipCursor();
    ScreenRect GetVirtualDesktopBounds();
    IReadOnlyList<CandidateWindow> ListSelectableWindows();
}
