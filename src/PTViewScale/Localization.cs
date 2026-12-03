static class Localization
{
    internal const string DefaultLanguage = "vi";
    internal const string EnglishLanguage = "en";

    internal static string CurrentLanguage { get; private set; } = DefaultLanguage;
    internal static bool IsEnglish => CurrentLanguage == EnglishLanguage;

    internal static string NormalizeLanguage(string? language) =>
        string.Equals(language?.Trim(), EnglishLanguage, StringComparison.OrdinalIgnoreCase)
            ? EnglishLanguage
            : DefaultLanguage;

    internal static void SetLanguage(string? language) =>
        CurrentLanguage = NormalizeLanguage(language);

    internal static string T(string vi, string en) => IsEnglish ? en : vi;

    internal static string? TranslateKnownMessage(string? message)
    {
        if (!IsEnglish || string.IsNullOrWhiteSpace(message)) return message;

        if (message.StartsWith("Hết thời gian xác nhận 15 giây", StringComparison.Ordinal))
            return "15-second confirmation timed out; display reverted to original mode.";

        return message switch
        {
            "Chưa tìm thấy cửa sổ Play Together." => "Play Together window not found.",
            "Tìm thấy nhiều cửa sổ Play Together. Hãy chỉ mở một cửa sổ." => "Multiple Play Together windows found. Keep only one window open.",
            "Chiều rộng phải lớn hơn hoặc bằng chiều cao." => "Width must be greater than or equal to height.",
            "Kích thước vượt quá giới hạn hỗ trợ." => "Size exceeds supported limits.",
            "Một phiên khung rộng đang chạy hoặc đang khôi phục." => "Another wide-view session is running or restoring.",
            "Hãy mở game ở chế độ cửa sổ bình thường rồi thử lại." => "Open the game in normal windowed mode and try again.",
            "Cửa sổ hoặc màn hình đã thay đổi; hãy thử lại." => "Window or display changed; please try again.",
            "Cửa sổ game không phản hồi; hãy thử lại khi game hoạt động." => "Game window is not responding; try again when the game is active.",
            "Không tìm thấy màn hình đang hoạt động." => "No active display found.",
            "Không tìm thấy màn hình ngang (0°) có chế độ hợp lệ." => "No landscape (0°) display with valid modes found.",
            "Không hỗ trợ đổi chế độ màn hình qua phiên điều khiển từ xa." => "Display mode switching is not supported over a remote session.",
            "Một phiên màn hình khác đang chạy." => "Another display session is already running.",
            "Chế độ được chọn không được màn hình hỗ trợ." => "Selected mode is not supported by the display.",
            "Màn hình đã thay đổi; từ chối áp dụng." => "Display changed; apply refused.",
            "Màn hình hoặc bố cục đa màn hình đã thay đổi; không thể khôi phục tự động an toàn." => "Display or multi-monitor layout changed; cannot auto-restore safely.",
            "Chưa khôi phục được màn hình gốc." => "Original display mode has not been restored yet.",
            "Tiến trình khôi phục màn hình đã dừng bất ngờ." => "Display restore watchdog stopped unexpectedly.",
            "Tiến trình khôi phục đã dừng bất ngờ. Hãy kiểm tra cửa sổ game." => "Viewport restore watchdog stopped unexpectedly. Check the game window.",
            "Không xác minh được lớp cửa sổ game." => "Unable to verify game window class.",
            "Không đủ quyền chỉnh cửa sổ game (game đang chạy quyền Admin). Hãy chạy PT ViewScale bằng Run as administrator." => "Insufficient permissions to modify the game window (game is running as Administrator). Run PT ViewScale as administrator.",
            _ => TranslatePatternMessage(message)
        };
    }

    static string TranslatePatternMessage(string message)
    {
        if (message.StartsWith("Kích thước tối thiểu là ", StringComparison.Ordinal))
            return message.Replace("Kích thước tối thiểu là ", "Minimum size is ", StringComparison.Ordinal);
        if (message.StartsWith("Không thể quét màn hình: ", StringComparison.Ordinal))
            return "Unable to scan displays: " + TranslateKnownMessage(message["Không thể quét màn hình: ".Length..]);
        if (message.StartsWith("Màn hình hiện tại (", StringComparison.Ordinal))
            return message
                .Replace("Màn hình hiện tại (", "Current display (", StringComparison.Ordinal)
                .Replace(") nhỏ hơn khung ", ") is smaller than ", StringComparison.Ordinal);
        if (message.StartsWith("Game hoặc màn hình không giữ được khung ", StringComparison.Ordinal))
            return message.Replace("Game hoặc màn hình không giữ được khung ", "Game or display did not keep ", StringComparison.Ordinal);
        if (message.StartsWith("Chưa tìm thấy cửa sổ ", StringComparison.Ordinal) && message.EndsWith(".", StringComparison.Ordinal))
        {
            string proc = message["Chưa tìm thấy cửa sổ ".Length..^1];
            return $"{proc} window not found.";
        }
        return message;
    }

    internal static class Profiles
    {
        internal static string Header => T("Preset cá nhân", "Custom presets");
        internal static string SaveButton => T("Lưu preset", "Save preset");
        internal static string NamePlaceholder => T("Tên preset (VD: Săn cá 32:9)", "Preset name (e.g. 32:9 Wide)");
        internal static string NamePrompt => T("Nhập tên preset", "Enter preset name");
        internal static string DeleteTooltip => T("Xóa preset", "Delete preset");
        internal static string EmptyHint => T("Chưa có preset cá nhân (tối đa 5)", "No custom presets yet (max 5)");
        internal static string LimitReached => T("Đã đạt tối đa 5 preset cá nhân.", "Maximum of 5 custom presets reached.");
        internal static string InvalidInput => T("Hãy nhập tên preset và kích thước hợp lệ.", "Enter a valid preset name and size.");
        internal static string Saved(string name) => T($"Đã lưu preset \"{name}\".", $"Saved preset \"{name}\".");
        internal static string TrayMenuHeader => T("Preset nhanh", "Quick presets");
        internal static string TrayEmpty => T("(Chưa có preset)", "(No presets)");
    }

    internal static class Updates
    {
        internal static string CheckButton => T("Kiểm tra cập nhật", "Check for updates");
        internal static string UpdateNowButton(string version) => T($"Cập nhật ngay (v{version})", $"Update now (v{version})");
        internal static string UpdatingButton => T("Đang cập nhật...", "Updating...");
        internal static string Checking => T("Đang kiểm tra cập nhật...", "Checking for updates...");
        internal static string UpToDate(string version) => T($"Đã là bản mới nhất (v{version})", $"Up to date (v{version})");
        internal static string Available(string version) => T($"Có bản mới v{version} — bấm để mở trang tải", $"Update available: v{version} — click to download");
        internal static string AvailableAuto(string version) => T($"Có bản mới v{version} — bấm Cập nhật ngay để tải & cài đè", $"Update available: v{version} — click Update now to install");
        internal static string FetchingSums => T("Đang lấy mã xác minh SHA-256...", "Fetching SHA-256 checksums...");
        internal static string Downloading(int pct, double receivedMb, double totalMb) =>
            T($"Đang tải bản cập nhật... {pct}% ({receivedMb:F1} / {totalMb:F1} MB)", $"Downloading update... {pct}% ({receivedMb:F1} / {totalMb:F1} MB)");
        internal static string DownloadingUnknown(double receivedMb) =>
            T($"Đang tải bản cập nhật... ({receivedMb:F1} MB)", $"Downloading update... ({receivedMb:F1} MB)");
        internal static string Verifying => T("Đang xác minh toàn vẹn SHA-256...", "Verifying SHA-256 integrity...");
        internal static string Extracting => T("Đang giải nén gói cập nhật...", "Extracting update package...");
        internal static string Installing => T("Đang cài đè và khởi động lại...", "Installing update and restarting...");
        internal static string Cancelled => T("Đã hủy cập nhật (cần quyền ghi thư mục).", "Update cancelled (folder write permission required).");
        internal static string Failed(string reason) => T($"Cập nhật thất bại: {reason}", $"Update failed: {reason}");
        internal static string ConnectionError => T("Không kiểm tra được cập nhật (lỗi kết nối).", "Unable to check for updates (connection error).");
    }

    internal static class Obsidian
    {
        internal static string SettingsTooltip => T("Cài đặt", "Settings");
        internal static string SettingsTitle => T("Cài đặt", "Settings");
        internal static string SettingsBack => T("← Quay lại", "← Back");
        internal static string SettingsGeneralHeader => T("Chung", "General");
        internal static string SettingsTrayHint => T("Giữ ứng dụng chạy nền để dùng phím tắt nhanh", "Keep running in background for global hotkeys");
        internal static string SettingsStartupHint => T("Tự mở ở khay hệ thống khi đăng nhập Windows", "Launch minimized to tray on Windows sign-in");
        internal static string AnimationsToggle => T("Bật hiệu ứng chuyển cảnh mượt", "Enable smooth UI transitions");
        internal static string SettingsAnimHint => T("Hiệu ứng chuyển đổi mượt trong giao diện", "Smooth transitions across panels and previews");
        internal static string SettingsLanguageLabel => T("Ngôn ngữ hiển thị", "Display language");
        internal static string SettingsLanguageHint => T("Áp dụng ngay cho toàn bộ giao diện", "Applies immediately across the app");
        internal static string SettingsHotkeysHeader => T("Phím tắt", "Keyboard Shortcuts");
        internal static string SettingsToolsHeader => T("CẬP NHẬT & CHẨN ĐOÁN", "UPDATES & DIAGNOSTICS");
        internal static string SettingsUpdatesHeader => T("Cập nhật", "Updates");
        internal static string SettingsUpdatesDesc => T("Kiểm tra bản phát hành mới nhất từ GitHub Releases.", "Check GitHub Releases for the latest version.");
        internal static string SettingsDiagHeader => T("Chẩn đoán", "Diagnostics");
        internal static string SettingsDiagDesc => T("Xuất thông tin màn hình, GPU và nhật ký hoạt động để hỗ trợ xử lý lỗi.", "Export display, GPU, and runtime logs for troubleshooting.");
        internal static string SettingsCurrentVersionLabel => T("Phiên bản hiện tại", "Current version");
        internal static string OpenLogsButton => T("Mở thư mục log", "Open logs folder");
        internal static string SettingsAboutHeader => T("THÔNG TIN & AN TOÀN", "ABOUT & SAFETY");
        internal static string SettingsAboutSafety => T(
            "Chỉ dùng Windows API chuẩn (SetWindowPos / ChangeDisplaySettingsEx). Không can thiệp file game, không ghi đè registry màn hình, tự hoàn tác sau 15 giây nếu chưa xác nhận.",
            "Uses standard Windows APIs only (SetWindowPos / ChangeDisplaySettingsEx). Never modifies game files or display registry; auto-reverts in 15s unless confirmed.");

        internal static string SettingsNavGeneralTitle => T("Chung", "General");
        internal static string SettingsNavGeneralSub => T("Khay hệ thống & ngôn ngữ", "Tray, startup, language");
        internal static string SettingsNavHotkeysTitle => T("Phím tắt", "Shortcuts");
        internal static string SettingsNavHotkeysSub => T("Tổ hợp phím toàn cục", "Global hotkeys");
        internal static string SettingsNavUpdatesTitle => T("Cập nhật", "Updates");
        internal static string SettingsNavUpdatesSub => T("Kiểm tra phiên bản mới", "Check for new releases");
        internal static string SettingsNavDiagTitle => T("Chẩn đoán", "Diagnostics");
        internal static string SettingsNavDiagSub => T("Báo cáo hệ thống & log", "System report & logs");
        internal static string SettingsNavAboutTitle => T("Thông tin", "About");
        internal static string SettingsNavAboutSub => T("Phiên bản & cơ chế an toàn", "Version & safety model");

        internal static string PtCardTitle => "Play Together";
        internal static string PtCardSubtitle => T("Khung rộng không viền · Mở rộng góc nhìn", "Borderless wide frame · Expand FOV");
        internal static string PreviewHeader => T("XEM TRƯỚC KHUNG HÌNH", "LIVE VIEWPORT PREVIEW");
        internal static string PreviewSubtitle => T("Tỷ lệ khung hình trực tiếp", "Live aspect ratio");
        internal static string PreviewMonitorPrefix => T("MÀN HÌNH:", "DISPLAY:");
        internal static string PreviewVisual => T("Chế độ trực quan", "Visual mode");
        internal static string PreviewTechnical => T("Chế độ kỹ thuật", "Technical mode");
        internal static string MetricTargetRes => T("ĐỘ PHÂN GIẢI", "TARGET RESOLUTION");
        internal static string MetricAspectFov => T("TỶ LỆ KHUNG HÌNH", "ASPECT RATIO");
        internal static string MetricMode => T("CHẾ ĐỘ", "MODE");
        internal static string MetricModeBorderless => T("Không viền", "Borderless");
        internal static string PtSummary(int monW, int monH) => T(
            $"Khung không viền · Màn hình {monW}×{monH}",
            $"Borderless frame · Display {monW}×{monH}");
        internal static string TechMonitorLabel => T("Màn hình gốc", "Native display");
        internal static string TechTargetLabel => T("Khung mục tiêu", "Target viewport");
        internal static string TechOffsetLabel => T("Vị trí căn giữa", "Centered offset");
        internal static string TechFovLabel => T("Hệ số tỷ lệ so với 16:9", "Aspect factor vs 16:9");
        internal static string TechApiLabel => T("Cơ chế Windows", "Windows API");

        internal static string ValCardTitle => "Valorant True Stretched";
        internal static string ValCardSubtitle => T("Đổi độ phân giải & tần số quét", "Display resolution & refresh rate");
        internal static string ValGpuReadyPill => T("Hướng dẫn", "Setup guide");
        internal static string ValPreviewHeader => T("SO SÁNH HIỂN THỊ", "DISPLAY COMPARISON");
        internal static string ValStageNative => T("Màn hình gốc", "Native display");
        internal static string ValStageTarget => T("Độ phân giải mới", "Target resolution");
        internal static string ValStageStretched => T("Giãn toàn màn", "True Stretched");
        internal static string ValStageStretchedSub => T("Full Panel (giãn đầy)", "Full Panel (stretched)");
        internal static string ValMetricWinLabel => T("Chế độ Windows Display", "Windows Display Mode");
        internal static string ValMetricGpuLabel => T("GPU Scaling (Driver)", "GPU Scaling (Driver)");
        internal static string ValMetricGpuValue => T("Cần bật Full Panel / Full-screen trong driver GPU", "Requires Full Panel / Full-screen in GPU driver");
        internal static string ValMetricSafetyLabel => T("Bảo vệ hoàn tác", "Safety Rollback");
        internal static string ValMetricSafetyValue => T("Tự hoàn tác sau 15s · Khôi phục khi thoát", "15s auto-revert · Auto-restore on exit");

        internal static string CustomCardTitle => T("Game khác", "Custom Game");
        internal static string CustomCardSubtitle => T("Khung không viền hoặc đổi màn hình", "Borderless frame or display mode");
        internal static string CustomPreviewHeader => T("XEM TRƯỚC CỬA SỔ", "WINDOW PREVIEW");
        internal static string CustomEmptyTitle => T("Chưa tìm thấy game", "No game windows found");
        internal static string CustomEmptySubtitle => T("Mở game hoặc ứng dụng rồi quét lại", "Open a game or app and scan again");
        internal static string TargetFrame => T("KHUNG MỤC TIÊU", "TARGET FRAME");
        internal static string Height => T("CHIỀU CAO", "HEIGHT");
        internal static string Visual => T("Trực quan", "Visual");
        internal static string Technical => T("Kỹ thuật", "Technical");
        internal static string GpuDetected => T("GPU đã nhận diện · Cần bật Full Panel trong trình điều khiển", "GPU detected · Enable Full Panel in driver");
        internal static string GpuGuideReady => T("Hướng dẫn cấu hình sẵn sàng (chưa xác minh tự động)", "Setup guide ready (not auto-verified)");
        internal static string CustomSelectWindow => T("Chọn cửa sổ game hoặc ứng dụng", "Select a game or application window");
        internal static string CustomScanWindows => T("Quét cửa sổ", "Scan windows");
        internal static string SettingsFooter => T("Thay đổi được lưu tự động", "Changes are saved automatically");
        internal static string ActiveSessionRestore => T("Đang có phiên hoạt động · Khôi phục trước khi thoát", "Active session · Restore before exiting");
        internal static string AboutEdition => "Obsidian Edition";
        internal static string AboutTagline => "Your screen. Your rules.";
        internal static string AboutPrecision => "Designed for precision.";
        internal static string AboutNative => "Native Windows API · Automatic Recovery";
        internal static string AboutSafety => T("Không can thiệp bộ nhớ hoặc chỉnh sửa tệp game.", "Does not modify game memory or files.");
        internal static string AboutWebsite => "Website";
        internal static string AboutGithub => "GitHub";
        internal static string AboutReleases => "Releases";
        internal static string AboutReport => T("Báo lỗi", "Report issue");
        internal static string CustomMetricProcess => T("TIẾN TRÌNH", "PROCESS");
        internal static string CustomMetricCurrent => T("HIỆN TẠI", "CURRENT");
        internal static string CustomMetricTarget => T("MỤC TIÊU", "TARGET");
        internal static string CustomMetricMode => T("CHẾ ĐỘ", "MODE");
        internal static string CustomModeDisplayShort => T("Màn hình + Hz", "Display + Hz");
        internal static string BottomApply => T("Áp dụng", "Apply");
        internal static string BottomRestore => T("Khôi phục", "Restore");
        internal static string BottomEnableWide => T("Bật khung rộng", "Enable wide view");
        internal static string BottomDisableWide => T("Tắt khung rộng", "Disable wide view");
        internal static string SettingsAboutVersion(string version) => T(
            $"PT ViewScale v{version} · Obsidian Edition",
            $"PT ViewScale v{version} · Obsidian Edition");
    }

    internal static class CustomGame
    {
        internal static string TabTitle => T("Game khác", "Custom Game");
        internal static string WindowHeader => T("CỬA SỔ GAME ĐANG CHẠY", "RUNNING GAME WINDOW");
        internal static string SelectPlaceholder => T("Chọn cửa sổ game đang chạy...", "Select a running game window...");
        internal static string NoWindowsFound => T("Không tìm thấy cửa sổ game nào đang mở", "No running game windows found");
        internal static string RescanButton => T("Quét lại", "Rescan");
        internal static string ModeHeader => T("CHẾ ĐỘ ÁP DỤNG", "APPLY MODE");
        internal static string ModeBorderless => T("Khung không viền", "Borderless frame");
        internal static string ModeBorderlessHint => T("Đổi kích thước cửa sổ · Giữ nguyên độ phân giải màn hình", "Resize game window · Keep native display resolution");
        internal static string ModeDisplay => T("Đổi độ phân giải + Hz", "Display resolution + Hz");
        internal static string ModeDisplayHint => T("Đổi chế độ màn hình toàn cục · Tự hoàn tác sau 15 giây nếu chưa giữ", "Switch display mode · Auto-reverts in 15s unless confirmed");
        internal static string AdminWarning => T(
            "Game đang chạy quyền Admin — hãy chạy PT ViewScale bằng Run as administrator để chỉnh cửa sổ.",
            "Game is running as Administrator — run PT ViewScale as administrator to resize its window.");
        internal static string AutoRestoreOnExit => T("Tự khôi phục khi game thoát", "Auto-restore when game exits");
        internal static string StatusSelectWindow => T("Chọn một cửa sổ game để bắt đầu", "Select a game window to begin");
        internal static string StatusReady => T("Sẵn sàng áp dụng", "Ready to apply");
        internal static string StatusBorderlessActive => T("Đang bật khung không viền", "Borderless frame active");
        internal static string StatusDisplayActive => T("Đang bật chế độ màn hình", "Display mode active");
        internal static string StatusError => T("Lỗi áp dụng", "Apply error");
        internal static string AutoRestoredNotice => T("Đã tự khôi phục sau khi game thoát", "Auto-restored after game exited");
    }

    internal static class GpuScaling
    {
        internal static string Header => T("Trợ lý GPU Scaling (kéo giãn toàn màn hình)", "GPU Scaling Assistant (Full-screen stretch)");
        internal static string DetectedGpu(string vendor) => T($"GPU phát hiện: {vendor}", $"Detected GPU: {vendor}");
        internal static string UnknownGuide => T(
            "Chưa nhận diện được GPU — hãy mở phần mềm điều khiển card đồ họa và bật Full-screen / Stretched.",
            "GPU not detected — open your graphics control panel and enable Full-screen / Stretched scaling.");
        internal static string NvidiaGuide => T(
            "NVIDIA Control Panel → Adjust desktop size and position → Full-screen.",
            "NVIDIA Control Panel → Adjust desktop size and position → Full-screen.");
        internal static string AmdGuide => T(
            "AMD Software → Display → Scaling Mode: Full panel.",
            "AMD Software → Display → Scaling Mode: Full panel.");
        internal static string IntelGuide => T(
            "Intel Graphics Command Center → Display → Scale: Stretched.",
            "Intel Graphics Command Center → Display → Scale: Stretched.");
        internal static string OpenPanelButton => T("Mở phần mềm GPU", "Open GPU panel");
        internal static string OpenNamedPanel(string appName) => T($"Mở {appName}", $"Open {appName}");
        internal static string OpenFailed => T(
            "Không mở được phần mềm GPU tự động. Hãy mở từ menu Start hoặc khay hệ thống.",
            "Unable to launch GPU control panel automatically. Open it from the Start menu or system tray.");
    }

    internal static class Diagnostics
    {
        internal static string ExportButton => T("Xuất báo cáo chẩn đoán", "Export diagnostics");
        internal static string Exporting => T("Đang xuất báo cáo...", "Exporting diagnostics...");
        internal static string ExportedAt(string path) => T($"Đã xuất báo cáo chẩn đoán tại: {path}", $"Diagnostics exported to: {path}");
        internal static string OpenFolderButton => T("Mở thư mục báo cáo", "Open report folder");
        internal static string ExportFailed(string error) => T($"Không xuất được báo cáo chẩn đoán: {error}", $"Failed to export diagnostics: {error}");
    }
}
