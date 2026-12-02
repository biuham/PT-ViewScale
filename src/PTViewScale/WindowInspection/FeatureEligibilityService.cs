namespace PTViewScale.WindowInspection;

internal static class FeatureEligibilityService
{
    public static IReadOnlyList<FeatureEligibilityItem> Evaluate(WindowSnapshot snapshot, FeatureEligibilityContext ctx)
    {
        ArgumentNullException.ThrowIfNull(snapshot);
        ArgumentNullException.ThrowIfNull(ctx);

        return
        [
            EvaluateWideView(snapshot, ctx),
            EvaluateMiniMode(snapshot, ctx),
            EvaluateFrameHold(snapshot, ctx),
            EvaluateSmartSnap(snapshot, ctx),
            EvaluateDisplayMode(snapshot, ctx),
            EvaluateFocusMode(snapshot, ctx)
        ];
    }

    static FeatureEligibilityItem EvaluateWideView(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (!s.Identity.IsWindowValid)
            return new("wide_view", FeatureEligibilityStatus.Unavailable, s.Identity.Hwnd == 0 ? "TargetNotFound" : "InvalidWindow", false, false);
        if (s.Identity.DetectedGame == DetectedGameKind.Valorant)
            return new("wide_view", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        if (ctx.IsWideViewActive)
            return new("wide_view", FeatureEligibilityStatus.Active, "ActiveNow", true, true);
        if (s.State.IsMinimized)
            return new("wide_view", FeatureEligibilityStatus.Unavailable, "WindowMinimized", true, false);
        if (!s.Geometry.ClientScreenBounds.IsValid)
            return new("wide_view", FeatureEligibilityStatus.Unavailable, "InvalidClientBounds", false, false);
        if (s.State.IsFullscreenLikeUnknown)
            return new("wide_view", FeatureEligibilityStatus.Unavailable, "FullscreenModeUnknown", false, false);
        return new("wide_view", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    static FeatureEligibilityItem EvaluateMiniMode(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (!s.Identity.IsWindowValid)
            return new("mini_mode", FeatureEligibilityStatus.Unavailable, s.Identity.Hwnd == 0 ? "TargetNotFound" : "InvalidWindow", false, false);
        if (s.Identity.DetectedGame == DetectedGameKind.Valorant)
            return new("mini_mode", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        if (s.Identity.DetectedGame != DetectedGameKind.PlayTogether)
            return new("mini_mode", FeatureEligibilityStatus.Unsupported, "PlayTogetherOnly", false, false);
        if (ctx.IsMiniModeActive)
            return new("mini_mode", FeatureEligibilityStatus.Active, "ActiveNow", true, true);
        if (s.State.IsMinimized)
            return new("mini_mode", FeatureEligibilityStatus.Unavailable, "WindowMinimized", true, false);
        if (!s.Geometry.ClientScreenBounds.IsValid)
            return new("mini_mode", FeatureEligibilityStatus.Unavailable, "InvalidClientBounds", false, false);
        return new("mini_mode", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    static FeatureEligibilityItem EvaluateFrameHold(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (!s.Identity.IsWindowValid)
            return new("frame_hold", FeatureEligibilityStatus.Unavailable, s.Identity.Hwnd == 0 ? "TargetNotFound" : "InvalidWindow", false, false);
        if (s.Identity.DetectedGame == DetectedGameKind.Valorant)
            return new("frame_hold", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        if (s.Identity.DetectedGame != DetectedGameKind.PlayTogether)
            return new("frame_hold", FeatureEligibilityStatus.Unsupported, "PlayTogetherOnly", false, false);
        if (ctx.IsFrameHoldActive)
            return new("frame_hold", FeatureEligibilityStatus.Active, "FrameHoldActive", true, true);
        if (s.State.IsMinimized)
            return new("frame_hold", FeatureEligibilityStatus.Unavailable, "WindowMinimized", true, false);
        if (!s.State.HasCaption)
            return new("frame_hold", FeatureEligibilityStatus.Unavailable, "MissingTitleBar", false, false);
        if (!s.State.IsForeground)
            return new("frame_hold", FeatureEligibilityStatus.RequiresForeground, "WindowNotForeground", true, false, "focus_game");
        return new("frame_hold", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    static FeatureEligibilityItem EvaluateSmartSnap(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (!s.Identity.IsWindowValid)
            return new("smart_snap", FeatureEligibilityStatus.Unavailable, s.Identity.Hwnd == 0 ? "TargetNotFound" : "InvalidWindow", false, false);
        if (s.Identity.DetectedGame == DetectedGameKind.Valorant)
            return new("smart_snap", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        if (s.Identity.DetectedGame != DetectedGameKind.PlayTogether)
            return new("smart_snap", FeatureEligibilityStatus.Unsupported, "PlayTogetherOnly", false, false);
        if (!ctx.IsMiniModeActive)
            return new("smart_snap", FeatureEligibilityStatus.RequiresMiniMode, "RequiresMiniMode", true, false, "enable_mini_mode");
        return new("smart_snap", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    static FeatureEligibilityItem EvaluateDisplayMode(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (ctx.IsDisplayTransitionActive)
            return new("display_mode", FeatureEligibilityStatus.Unavailable, "DisplayModeTransition", true, false);
        if (s.Identity.DetectedGame == DetectedGameKind.PlayTogether && !ctx.IsCustomSelected)
            return new("display_mode", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        return new("display_mode", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    static FeatureEligibilityItem EvaluateFocusMode(WindowSnapshot s, FeatureEligibilityContext ctx)
    {
        if (string.Equals(ctx.FocusModeState, "Locked", StringComparison.OrdinalIgnoreCase) ||
            string.Equals(ctx.FocusModeState, "Active", StringComparison.OrdinalIgnoreCase))
            return new("focus_mode", FeatureEligibilityStatus.Active, "ActiveNow", true, true);

        if (string.Equals(ctx.FocusModeState, "Suspended", StringComparison.OrdinalIgnoreCase))
            return new("focus_mode", FeatureEligibilityStatus.Suspended, "FocusModeSuspended", true, false);

        if (!s.Identity.IsWindowValid)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, s.Identity.Hwnd == 0 ? "TargetNotFound" : "InvalidWindow", false, false);
        if (s.Identity.DetectedGame == DetectedGameKind.Valorant)
            return new("focus_mode", FeatureEligibilityStatus.Unsupported, "UnsupportedGame", false, false);
        if (s.State.IsMinimized)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "WindowMinimized", true, false);
        if (s.State.IsFullscreenLikeUnknown)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "FullscreenModeUnknown", false, false);
        if (!s.Geometry.ClientScreenBounds.IsValid)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "InvalidClientBounds", false, false);
        if (ctx.IsFrameHoldActive)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "FrameHoldActive", true, false);
        if (ctx.IsDisplayTransitionActive)
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "DisplayModeTransition", true, false);
        if (s.Cursor.SystemConfinementDetected &&
            string.Equals(s.Cursor.OwnershipInferenceCode, "external_or_system_clip", StringComparison.Ordinal))
            return new("focus_mode", FeatureEligibilityStatus.Unavailable, "CursorAlreadyConfined", true, false);
        if (!s.State.IsForeground)
            return new("focus_mode", FeatureEligibilityStatus.RequiresForeground, "WindowNotForeground", true, false, "focus_game");

        return new("focus_mode", FeatureEligibilityStatus.Available, "ReadyToActivate", true, true);
    }

    public static string GetLocalizedStatus(FeatureEligibilityStatus status) => status switch
    {
        FeatureEligibilityStatus.Available => Localization.T("Khả dụng", "Available"),
        FeatureEligibilityStatus.Active => Localization.T("Đang bật", "Active"),
        FeatureEligibilityStatus.Suspended => Localization.T("Tạm ngừng", "Suspended"),
        FeatureEligibilityStatus.RequiresForeground => Localization.T("Cần tiêu điểm", "Requires foreground"),
        FeatureEligibilityStatus.RequiresMiniMode => Localization.T("Cần Mini Mode", "Requires Mini Mode"),
        FeatureEligibilityStatus.Unavailable => Localization.T("Không khả dụng", "Unavailable"),
        FeatureEligibilityStatus.Unsupported => Localization.T("Không hỗ trợ", "Unsupported"),
        _ => Localization.T("Không rõ", "Unknown")
    };

    public static string GetLocalizedNotEvaluatedStatus() =>
        Localization.T("Chưa đánh giá", "Not evaluated");

    public static string GetLocalizedReason(string reasonCode) => reasonCode switch
    {
        "ReadyToActivate" => Localization.T("Sẵn sàng kích hoạt.", "Ready to activate."),
        "ActiveNow" => Localization.T("Đang hoạt động trên cửa sổ này.", "Currently active on this window."),
        "TargetNotFound" => Localization.T("Chưa chọn cửa sổ game.", "Target game window not found."),
        "InvalidWindow" => Localization.T("Cửa sổ không còn hợp lệ hoặc đã đóng.", "Window is no longer valid or has closed."),
        "ProcessLookupFailed" => Localization.T("Không thể đọc thông tin tiến trình của cửa sổ.", "Unable to read process information for this window."),
        "UnsupportedGame" => Localization.T("Tính năng không áp dụng cho game đang chọn.", "Feature is not applicable to the selected game."),
        "PlayTogetherOnly" => Localization.T("Chỉ hỗ trợ Play Together (Steam).", "Play Together (Steam) only."),
        "WindowMinimized" => Localization.T("Cửa sổ đang thu nhỏ; hãy khôi phục trước.", "Window is minimized; restore it first."),
        "WindowNotForeground" => Localization.T("Được hỗ trợ — chuyển tiêu điểm sang cửa sổ đích để kích hoạt.", "Supported — focus the target window to activate."),
        "MissingTitleBar" => Localization.T("Cửa sổ không có thanh tiêu đề Windows hợp lệ.", "The selected game window does not have a valid Windows title bar."),
        "RequiresMiniMode" => Localization.T("Chỉ khả dụng khi Mini Mode đang bật.", "Only available while Mini Mode is active."),
        "DisplayModeTransition" => Localization.T("Màn hình đang trong quá trình chuyển đổi chế độ.", "Display mode transition is currently in progress."),
        "FrameHoldActive" => Localization.T("Đang xung đột hoặc bị giữ bởi Frame Hold.", "Frame Hold is currently active."),
        "CursorAlreadyConfined" => Localization.T("Phát hiện giới hạn chuột từ ứng dụng khác.", "External cursor confinement detected."),
        "InvalidClientBounds" => Localization.T("Kích thước vùng nội dung không hợp lệ.", "Client area bounds are invalid."),
        "FullscreenModeUnknown" => Localization.T("Cửa sổ toàn màn hình chưa xác định rõ chế độ.", "Fullscreen-like window — exact mode unknown."),
        "FocusModeSuspended" => Localization.T("Focus Mode đang tạm ngừng (chuột đã được giải phóng).", "Focus Mode is suspended (cursor released)."),
        _ => reasonCode
    };

    public static string GetLocalizedSuggestedAction(string? actionKey) => actionKey switch
    {
        "focus_game" => Localization.T("Đưa cửa sổ game lên tiêu điểm", "Focus the game window"),
        "enable_mini_mode" => Localization.T("Bật Mini Mode trước", "Enable Mini Mode first"),
        _ => string.Empty
    };

    public static string GetLocalizedFeatureName(string featureKey) => featureKey switch
    {
        "wide_view" => Localization.T("Khung rộng (Wide View)", "Wide View"),
        "mini_mode" => Localization.T("Chế độ thu gọn (Mini Mode)", "Mini Mode"),
        "frame_hold" => Localization.T("Giữ khung (Frame Hold)", "Frame Hold"),
        "smart_snap" => Localization.T("Bám góc thông minh (Smart Snap)", "Smart Snap"),
        "display_mode" => Localization.T("Chế độ màn hình (Display Mode)", "Display Mode"),
        "focus_mode" => Localization.T("Chế độ tập trung (Focus Mode)", "Focus Mode"),
        _ => featureKey
    };

    public static string GetLocalizedWindowMode(WindowModeKind mode) => mode switch
    {
        WindowModeKind.Windowed => Localization.T("Cửa sổ (Windowed)", "Windowed"),
        WindowModeKind.BorderlessWindow => Localization.T("Không viền (Borderless)", "Borderless Window"),
        WindowModeKind.BorderlessFullscreenInferred => Localization.T("Toàn màn hình không viền (suy đoán)", "Borderless Fullscreen (inferred)"),
        WindowModeKind.FullscreenLikeUnknown => Localization.T("Toàn màn hình (chưa rõ)", "Fullscreen-like (unknown)"),
        WindowModeKind.Maximized => Localization.T("Phóng to (Maximized)", "Maximized"),
        WindowModeKind.Minimized => Localization.T("Thu nhỏ (Minimized)", "Minimized"),
        _ => Localization.T("Không rõ", "Unknown")
    };

    public static string GetLocalizedGameKind(DetectedGameKind kind) => kind switch
    {
        DetectedGameKind.PlayTogether => "Play Together",
        DetectedGameKind.Valorant => "Valorant",
        DetectedGameKind.CustomGame => Localization.T("Game tùy chỉnh", "Custom Game"),
        _ => Localization.T("Khác / Tùy chỉnh", "Custom / Other")
    };

    public static string GetLocalizedFocusModeState(string? state) => state switch
    {
        "Disabled" => Localization.T("Đang tắt", "Disabled"),
        "Ready" => Localization.T("Sẵn sàng", "Ready"),
        "Arming" => Localization.T("Đang chuẩn bị", "Arming"),
        "Locked" => Localization.T("Đang khóa", "Locked"),
        "Suspended" => Localization.T("Tạm ngừng", "Suspended"),
        "Active" => Localization.T("Đang bật", "Active"),
        "Free" => Localization.T("Tự do", "Free"),
        null or "" => Localization.T("Không rõ", "Unknown"),
        _ => state
    };

    public static string GetLocalizedOwnershipInference(string? code) => code switch
    {
        "none" => Localization.T("Không giới hạn", "None"),
        "external_or_system_clip" => Localization.T("Ứng dụng khác hoặc hệ thống", "External app or system"),
        "ptviewscale_active" => "PT ViewScale",
        "unknown" or null or "" => Localization.T("Không rõ", "Unknown"),
        _ => code
    };
}
