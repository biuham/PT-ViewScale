namespace PTViewScale.FocusMode;

using PTViewScale.WindowInspection;

internal enum FocusConfinementMode
{
    FreeCursor,
    LockToGame,
    LockToMonitor
}

internal enum FocusModeState
{
    Disabled,
    Unavailable,
    Ready,
    Arming,
    Activating,
    Locked,
    Suspended,
    Releasing,
    Error
}

internal sealed record FocusModeStatus(
    FocusModeState State,
    bool Enabled,
    FocusConfinementMode ConfinementMode,
    string ReasonCode,
    string LocalizedMessage,
    nint TargetHwnd = 0,
    string? TargetProcessName = null,
    string? TargetDisplayName = null,
    ScreenRect? ActiveClipRect = null,
    int ArmingSecondsRemaining = 0,
    string? SessionToken = null,
    bool ExternalConflictDetected = false);

internal sealed record FocusTargetRequest(
    nint Hwnd,
    DetectedGameKind GameKind,
    bool AllowCustomGame = false);

internal static class FocusModeLocalization
{
    internal static string FeatureName =>
        Localization.T("Chế độ tập trung", "Focus Mode");

    internal static string ReleaseCursorLabel =>
        Localization.T("Giải phóng chuột", "Release Cursor");

    internal static string ModeLabel(FocusConfinementMode mode) => mode switch
    {
        FocusConfinementMode.FreeCursor => Localization.T("Chuột tự do", "Free Cursor"),
        FocusConfinementMode.LockToGame => Localization.T("Giới hạn trong game", "Lock to Game"),
        FocusConfinementMode.LockToMonitor => Localization.T("Giới hạn trong màn hình", "Lock to Monitor"),
        _ => mode.ToString()
    };

    internal static string StateLabel(FocusModeState state) => state switch
    {
        FocusModeState.Disabled => Localization.T("Đang tắt", "Disabled"),
        FocusModeState.Unavailable => Localization.T("Không khả dụng", "Unavailable"),
        FocusModeState.Ready => Localization.T("Sẵn sàng", "Ready"),
        FocusModeState.Arming => Localization.T("Đang chờ chuyển cửa sổ", "Arming"),
        FocusModeState.Activating => Localization.T("Đang kích hoạt", "Activating"),
        FocusModeState.Locked => Localization.T("Đã giới hạn chuột", "Cursor Locked"),
        FocusModeState.Suspended => Localization.T("Tạm ngừng", "Suspended"),
        FocusModeState.Releasing => Localization.T("Đang giải phóng", "Releasing"),
        FocusModeState.Error => Localization.T("Lỗi", "Error"),
        _ => state.ToString()
    };

    internal static string FormatReasonMessage(
        string reasonCode,
        int armingSecondsRemaining = 0,
        string? targetName = null) => reasonCode switch
    {
        "disabled" => Localization.T(
            "Chế độ tập trung đang tắt.",
            "Focus Mode is disabled."),
        "free_cursor" => Localization.T(
            "Đang ở chế độ Chuột tự do.",
            "Free Cursor mode is active."),
        "ready" => Localization.T(
            "Sẵn sàng giới hạn chuột.",
            "Ready to confine cursor."),
        "arming" => Localization.T(
            $"Chuyển về cửa sổ game trong {armingSecondsRemaining} giây để khóa chuột.",
            $"Switch to the game window within {armingSecondsRemaining}s to lock cursor."),
        "activating" => Localization.T(
            "Đang xác minh cửa sổ và khởi tạo bảo vệ chuột...",
            "Verifying window and starting cursor watchdog..."),
        "locked" => string.IsNullOrWhiteSpace(targetName)
            ? Localization.T("Đã giới hạn chuột.", "Cursor Locked.")
            : Localization.T($"Đã giới hạn chuột trong {targetName}.", $"Cursor locked to {targetName}."),
        "TargetNotFound" => Localization.T(
            "Chưa tìm thấy cửa sổ mục tiêu.",
            "Target window not found."),
        "UnsupportedGame" => Localization.T(
            "Trò chơi này chưa được bật hỗ trợ Chế độ tập trung.",
            "Focus Mode is not enabled for this game."),
        "InvalidWindow" => Localization.T(
            "Cửa sổ mục tiêu không còn hợp lệ.",
            "Target window is no longer valid."),
        "WindowMinimized" => Localization.T(
            "Cửa sổ game đang thu nhỏ.",
            "Game window is minimized."),
        "WindowNotVisible" => Localization.T(
            "Cửa sổ game đang ẩn.",
            "Game window is not visible."),
        "WindowNotForeground" => Localization.T(
            "Cửa sổ game không ở tiền cảnh.",
            "Game window is not in the foreground."),
        "FullscreenModeUnknown" => Localization.T(
            "Không hỗ trợ cửa sổ toàn màn hình chưa xác minh.",
            "Unverified fullscreen-like window is not supported."),
        "InvalidClientBounds" => Localization.T(
            "Vùng nội dung hoặc màn hình của cửa sổ không hợp lệ.",
            "Window client or monitor bounds are invalid."),
        "FrameHoldActive" => Localization.T(
            "Không thể kích hoạt khi Frame Hold đang hoạt động.",
            "Cannot activate while Frame Hold is active."),
        "DisplayModeTransition" => Localization.T(
            "Đang chuyển chế độ hiển thị.",
            "Display mode transition is in progress."),
        "ModeTransitionActive" => Localization.T(
            "Đang chuyển chế độ cửa sổ.",
            "Window mode transition is in progress."),
        "CursorAlreadyConfined" => Localization.T(
            "Phát hiện giới hạn chuột từ ứng dụng khác.",
            "External cursor confinement detected."),
        "ExternalClipConflict" => Localization.T(
            "Phát hiện giới hạn chuột từ ứng dụng khác; đã ngừng phiên.",
            "External cursor confinement detected; session relinquished."),
        "WatchdogFailed" => Localization.T(
            "Không thể khởi tạo tiến trình bảo vệ chuột; từ chối khóa.",
            "Failed to start cursor recovery watchdog; lock refused."),
        "WatchdogExited" => Localization.T(
            "Tiến trình bảo vệ chuột đã dừng bất ngờ; đã giải phóng chuột.",
            "Cursor recovery watchdog exited unexpectedly; cursor released."),
        "ClipFailed" => Localization.T(
            "Không thể áp dụng giới hạn chuột Win32.",
            "Failed to apply Win32 cursor clip."),
        "ReleaseFailed" => Localization.T(
            "Không xác minh được việc giải phóng chuột.",
            "Unable to verify cursor release."),
        "WindowGeometryChanged" => Localization.T(
            "Vị trí, kích thước hoặc màn hình cửa sổ đã thay đổi.",
            "Window position, size, or display changed."),
        "IdentityChanged" => Localization.T(
            "Tiến trình hoặc cửa sổ mục tiêu đã thay đổi.",
            "Target window identity changed."),
        "SessionLocked" => Localization.T(
            "Phiên Windows đã khóa; đã giải phóng chuột.",
            "Windows session locked; cursor released."),
        "DisplayChanged" => Localization.T(
            "Cấu hình màn hình đã thay đổi; đã giải phóng chuột.",
            "Display configuration changed; cursor released."),
        "PowerSuspended" => Localization.T(
            "Hệ thống sắp ngủ hoặc đổi nguồn; đã giải phóng chuột.",
            "System power state changed; cursor released."),
        "ArmingTimeout" => Localization.T(
            "Hết thời gian chờ chuyển về cửa sổ game.",
            "Timed out waiting for game window focus."),
        "manual_release" => Localization.T(
            "Đã giải phóng chuột.",
            "Cursor released."),
        "EmergencyRelease" => Localization.T(
            "Đã giải phóng chuột khẩn cấp.",
            "Emergency cursor release completed."),
        "WideViewTransition" => Localization.T(
            "Đã giải phóng chuột trước khi chuyển Wide View.",
            "Cursor released for Wide View transition."),
        "MiniModeTransition" => Localization.T(
            "Đã giải phóng chuột trước khi chuyển Mini Mode.",
            "Cursor released for Mini Mode transition."),
        "SmartSnapTransition" => Localization.T(
            "Đã giải phóng chuột trước khi đổi vị trí Smart Snap.",
            "Cursor released for Smart Snap reposition."),
        "FrameHoldTransition" => Localization.T(
            "Đã giải phóng chuột trước khi bật Frame Hold.",
            "Cursor released for Frame Hold."),
        _ => Localization.T(
            "Đã giải phóng hoặc tạm ngừng phiên giới hạn chuột.",
            "Focus Mode session released or suspended.")
    };
}
