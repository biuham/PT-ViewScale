using System.Windows;
using System.Windows.Controls;

namespace PTViewScale.UI;

public partial class SettingsPanel : UserControl
{
    public event EventHandler? SettingsChanged;
    public event EventHandler<string>? ActionRequested;
    public event EventHandler? BackRequested;

    public SettingsPanel() => InitializeComponent();

    public int LanguageIndex { get => LanguageChoice.SelectedIndex; set => LanguageChoice.SelectedIndex = value; }
    public bool MinimizeToTray { get => Tray.IsChecked == true; set => Tray.IsChecked = value; }
    public bool StartWithWindows { get => Startup.IsChecked == true; set => Startup.IsChecked = value; }
    public bool AnimationsEnabled { get => Animations.IsChecked == true; set => Animations.IsChecked = value; }
    public string ToggleHotkey { get => ToggleShortcut.Text; set => ToggleShortcut.Text = value; }
    public string RestoreHotkey { get => RestoreShortcut.Text; set => RestoreShortcut.Text = value; }
    public bool FrameHoldEnabled { get => FrameHoldEnabledCheck.IsChecked == true; set => FrameHoldEnabledCheck.IsChecked = value; }
    public string FrameHoldHotkey { get => FrameHoldShortcut.Text; set => FrameHoldShortcut.Text = value; }
    public string Version { set { CurrentVersion.Text = value; AboutVersion.Text = value; } }
    public string Status { set => UpdateStatus.Text = value; }

    public void ApplyLanguage(bool isVi)
    {
        BackButton.Content = isVi ? "← Quay lại" : "← Back";
        SettingsHeading.Text = isVi ? "Cài đặt" : "Settings";
        NavGeneral.Content = isVi ? "Chung" : "General";
        NavHotkeys.Content = isVi ? "Phím tắt" : "Keyboard Shortcuts";
        NavUpdates.Content = isVi ? "Cập nhật" : "Updates";
        NavDiagnostics.Content = isVi ? "Chẩn đoán" : "Diagnostics";
        NavAbout.Content = isVi ? "Giới thiệu" : "About";

        GeneralTitle.Text = isVi ? "Cài đặt chung" : "General";
        LanguageLabel.Text = isVi ? "Ngôn ngữ" : "Language";
        Tray.Content = isVi ? "Thu nhỏ xuống khay hệ thống" : "Minimize to system tray";
        Startup.Content = isVi ? "Khởi động cùng Windows" : "Start with Windows";
        Animations.Content = isVi ? "Hiệu ứng chuyển cảnh nhẹ" : "Subtle UI transitions";

        HotkeysTitle.Text = isVi ? "Phím tắt toàn cục" : "Keyboard Shortcuts";
        ToggleLabel.Text = isVi ? "Bật / tắt tab đang chọn" : "Toggle active tab";
        RestoreLabel.Text = isVi ? "Khôi phục khẩn cấp" : "Emergency restore";
        ConfigureToggleBtn.Content = isVi ? "Đổi phím" : "Configure";
        ConfigureRestoreBtn.Content = isVi ? "Đổi phím" : "Configure";
        ResetShortcutsBtn.Content = isVi ? "Đặt lại mặc định" : "Reset to defaults";
        FrameHoldEnabledCheck.Content = isVi ? "Bật giữ khung hình" : "Enable Frame Hold";
        FrameHoldShortcutLabel.Text = isVi ? "Phím tắt giữ khung hình" : "Frame Hold Hotkey";
        ConfigureFrameHoldBtn.Content = ConfigureToggleBtn.Content;
        ResetFrameHoldBtn.Content = isVi ? "Đặt lại mặc định" : "Reset to Default";

        UpdatesTitle.Text = isVi ? "Cập nhật" : "Updates";
        CheckUpdatesBtn.Content = isVi ? "Kiểm tra cập nhật" : "Check for Updates";
        OpenReleasesBtn.Content = isVi ? "Mở trang phát hành" : "Open Releases";
        OpenWebsiteBtn.Content = isVi ? "Mở trang chủ" : "Open Website";

        DiagnosticsTitle.Text = isVi ? "Chẩn đoán" : "Diagnostics";
        DiagnosticsNote.Text = isVi
            ? "Xuất gói thông tin chẩn đoán cục bộ đã ẩn danh để hỗ trợ kiểm tra lỗi. Không tự động gửi dữ liệu ra ngoài."
            : "Export a sanitized local diagnostic bundle for troubleshooting. No telemetry is ever sent automatically.";
        ExportDiagnosticsBtn.Content = isVi ? "Xuất báo cáo chẩn đoán" : "Export diagnostic report";
        OpenLogsBtn.Content = isVi ? "Mở thư mục nhật ký" : "Open logs folder";

        AboutSafety.Text = isVi
            ? "Chỉ sử dụng Windows Display & Window API hợp lệ. Không DLL injection, không sửa bộ nhớ/tệp game, không vượt anti-cheat. Giấy phép MIT."
            : "Uses legitimate Windows Display & Window APIs only. Zero DLL injection, zero memory/file edits, zero anti-cheat bypass. MIT License.";
    }

    private void Changed(object sender, RoutedEventArgs e)
    {
        if (IsLoaded) SettingsChanged?.Invoke(this, EventArgs.Empty);
    }

    private void Action_Click(object sender, RoutedEventArgs e)
        => ActionRequested?.Invoke(this, (string)((Button)sender).Tag);

    private void Back_Click(object sender, RoutedEventArgs e)
        => BackRequested?.Invoke(this, EventArgs.Empty);

    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GeneralPanel is null) return;
        UIElement[] panels = { GeneralPanel, KeyboardPanel, UpdatesPanel, DiagnosticsPanel, AboutPanel };
        for (int i = 0; i < panels.Length; i++)
            panels[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
    }
}
