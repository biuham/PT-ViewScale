using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PTViewScale.MiniMode;
using PTViewScale.MonitorPicker;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow
{
    const int MiniModeHotkey = 3;
    const int WmDisplayChange = 0x007E;

    HotkeyBinding miniModeBinding = HotkeyBinding.DefaultMiniMode;
    bool canMiniModeHotkey;
    MiniModeSession? miniModeSession;
    Forms.ToolStripMenuItem? trayMiniModeItem;
    string? miniModeErrorHint;

    readonly MonitorPickerService monitorPickerService = new();
    readonly MonitorIdentifyOverlayManager monitorIdentifyOverlay = new();
    MonitorPickerSnapshot? lastMonitorSnapshot;
    string? savedValMonitorStableKey;
    bool valMonitorAutoDetect = true;
    bool updatingMiniModeUi;
    bool updatingMonitorPickerUi;

    void InitializeV14(ViewportSession.SavedSettings saved)
    {
        miniModeBinding = HotkeyBinding.NormalizeMiniMode(
            saved.MiniModeHotkey ?? saved.MiniViewHotkey, toggleBinding, restoreBinding, frameHoldBinding);
        savedValMonitorStableKey = saved.ValMonitorStableKey;
        valMonitorAutoDetect = !string.Equals(saved.ValMonitorSelectionMode, "Manual", StringComparison.OrdinalIgnoreCase);

        updatingMonitorPickerUi = true;
        ValAutoDetectCheck.IsChecked = valMonitorAutoDetect;
        updatingMonitorPickerUi = false;

        var preset = Enum.TryParse<MiniModeSizePreset>(saved.MiniModeSizePreset, ignoreCase: true, out var parsedPreset)
            ? parsedPreset
            : MiniModeSizePreset.Medium;
        var snapPos = Enum.TryParse<MiniModeSnapPosition>(saved.MiniModeSnapPosition, ignoreCase: true, out var parsedSnap)
            ? parsedSnap
            : MiniModeSnapPosition.BottomRight;

        miniModeSession = new MiniModeSession();
        miniModeSession.UpdateConfig(new MiniModeConfig(
            SizePreset: preset,
            CustomWidth: saved.MiniModeCustomWidth,
            CustomHeight: saved.MiniModeCustomHeight,
            AlwaysOnTop: saved.MiniModeAlwaysOnTop,
            SavedLeft: saved.MiniModeLeft,
            SavedTop: saved.MiniModeTop,
            SnapPosition: snapPos,
            MagneticSnap: saved.MiniModeMagneticSnap,
            SavedMonitorId: saved.MiniModeMonitorId), applyIfActive: false);
        miniModeSession.StatusChanged += (_, _) => Dispatcher.BeginInvoke(RefreshMiniModeUi);
        miniModeSession.ConfigChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            RefreshMiniModeUi();
            if (!initializing) SaveCurrentSettings();
        });

        updatingMiniModeUi = true;
        MiniModeCustomWidthInput.Text = miniModeSession.Config.CustomWidth.ToString();
        MiniModeCustomHeightInput.Text = miniModeSession.Config.CustomHeight.ToString();
        updatingMiniModeUi = false;

        trayMiniModeItem = new Forms.ToolStripMenuItem("Mini Mode", null, (_, _) => Dispatcher.BeginInvoke(HandleMiniModeToggle));
        int insertIndex = trayMenu.Items.IndexOf(trayRestoreItem);
        if (insertIndex >= 0)
            trayMenu.Items.Insert(insertIndex + 1, trayMiniModeItem);
    }

    void ApplyLanguageV14()
    {
        MiniModeHeader.Text = Localization.T("Mini Mode · Chế độ thu nhỏ", "Mini Mode");
        MiniModeSubtitle.Text = Localization.T(
            "Thu nhỏ và ghim cửa sổ game thật, tương tác trực tiếp trong khi đa nhiệm.",
            "Resize and pin your actual game window. Play directly while multitasking.");
        MiniModeSizeLabel.Text = Localization.T("KÍCH THƯỚC CỬA SỔ", "WINDOW SIZE");
        MiniModeSizeSmallTitle.Text = Localization.T("Nhỏ", "Small");
        MiniModeSizeMediumTitle.Text = Localization.T("Vừa", "Medium");
        MiniModeSizeLargeTitle.Text = Localization.T("Lớn", "Large");
        MiniModeSizeCustomTitle.Text = Localization.T("Tùy chỉnh", "Custom");
        MiniModeApplyCustomButton.Content = Localization.T("Áp dụng", "Apply");
        MiniModeAlwaysOnTopCheck.Content = Localization.T("Luôn nổi", "Always on Top");
        MiniModeRestoreButton.Content = Localization.T("Khôi phục", "Restore");
        MiniModeSmartSnapButtonText.Text = Localization.T("Vị trí", "Position");
        SmartSnapPopupTitle.Text = "Smart Snap";
        SmartSnapPositionLabel.Text = Localization.T("Vị trí cửa sổ", "Position");
        SmartSnapTopLeftText.Text = Localization.T("Góc trên trái", "Top Left");
        SmartSnapTopRightText.Text = Localization.T("Góc trên phải", "Top Right");
        SmartSnapCenterText.Text = Localization.T("Chính giữa", "Center");
        SmartSnapBottomLeftText.Text = Localization.T("Góc dưới trái", "Bottom Left");
        SmartSnapBottomRightText.Text = Localization.T("Góc dưới phải", "Bottom Right");
        SmartSnapLastPositionText.Text = Localization.T("Vị trí cuối cùng", "Last Position");
        SmartSnapMagneticLabel.Text = Localization.T("Tự căn sát mép", "Magnetic Snap");
        SmartSnapMagneticHint.Text = Localization.T(
            "Tự động hít sát mép màn hình khi kéo thả cửa sổ lại gần.",
            "Automatically snaps to screen edges when dragged nearby.");

        SettingsMiniModeKeyLabel.Text = Localization.T("Phím tắt Mini Mode", "Mini Mode Hotkey");
        SettingsMiniModeKeyHint.Text = Localization.T(
            "Thu nhỏ và ghim cửa sổ game Play Together thật, bấm lần nữa để khôi phục.",
            "Resize and pin the actual Play Together window; press again to restore.");
        ResetMiniModeHotkeyButton.Content = "↺";
        ResetMiniModeHotkeyButton.ToolTip = Localization.T("Đặt lại mặc định", "Reset to Default");
        ResetFrameHoldHotkeyButton.Content = "↺";
        ResetFrameHoldHotkeyButton.ToolTip = Localization.T("Đặt lại mặc định", "Reset to Default");

        SettingsGeneralSubtitle.Text = Localization.T("Quản lý trải nghiệm PT ViewScale.", "Manage your PT ViewScale experience.");
        SettingsStartupSectionLabel.Text = Localization.T("Khởi động & hoạt động", "Startup & Behavior");
        SettingsAppearanceSectionLabel.Text = Localization.T("Giao diện & ngôn ngữ", "Appearance & Language");

        SettingsHotkeysSubtitle.Text = Localization.T("Quản lý các tổ hợp phím điều khiển PT ViewScale.", "Manage global and game hotkeys.");
        SettingsGlobalControlsLabel.Text = Localization.T("Điều khiển chung", "Global Controls");
        SettingsPtShortcutsLabel.Text = "Play Together";
        SettingsFrameHoldEnableHint.Text = Localization.T("Cho phép giữ và tiếp tục khung hình bằng phím tắt.", "Allow holding and resuming the game frame via hotkey.");
        SettingsFrameHoldKeyHint.Text = Localization.T("Mặc định: phím ` (dưới Esc)", "Default: grave accent (`) below Esc");
        SettingsHotkeysConflictNote.Text = Localization.T("Các phím tắt được kiểm tra xung đột trước khi lưu.", "Hotkeys are checked for conflicts before saving.");

        SettingsUpdatesSubtitle.Text = Localization.T("Kiểm tra bản phát hành mới và xem thay đổi trên GitHub Releases.", "Check for new releases and view changes on GitHub Releases.");
        SettingsUpdatesVersionVal.Text = $"v{AppLogger.AppVersion}";
        ViewChangelogButton.Content = Localization.T("Ghi chú phát hành ↗", "View Release Notes ↗");
        SettingsWhatsNewTitle.Text = Localization.T("Bản cập nhật không gian chơi game", "The Workspace Update");
        SettingsWhatsNewTagline.Text = Localization.T("Kiểm soát nhiều hơn. Tự do hơn.", "More control. More freedom.");
        SettingsWhatsNewItem1Title.Text = "Mini Mode";
        SettingsWhatsNewItem1Desc.Text = Localization.T(
            "Thu nhỏ và ghim chính cửa sổ Play Together thật, tương tác trực tiếp.",
            "Resize and pin your actual Play Together window with direct interaction.");
        SettingsWhatsNewItem2Title.Text = "Monitor Picker";
        SettingsWhatsNewItem2Desc.Text = Localization.T(
            "Chọn đúng màn hình chơi game cho Valorant trên hệ thống đa màn hình.",
            "Choose the right gaming display for Valorant on multi-monitor setups.");

        SettingsDiagDesc.Text = Localization.T("Thông tin hệ thống và công cụ hỗ trợ xử lý sự cố.", "System information and troubleshooting tools.");
        SettingsDiagOverviewHeader.Text = Localization.T("Tổng quan hệ thống", "System Overview");
        SettingsDiagToolsHeader.Text = Localization.T("Công cụ chẩn đoán", "Diagnostic Tools");
        DiagLabelApp.Text = Localization.T("Ứng dụng", "Application");
        DiagLabelOs.Text = "Windows";
        DiagLabelGpu.Text = "GPU";
        DiagLabelDisplays.Text = Localization.T("Màn hình hoạt động", "Active Displays");
        DiagLabelRes.Text = Localization.T("Độ phân giải", "Resolution");
        DiagLabelArch.Text = Localization.T("Kiến trúc", "Architecture");
        SettingsDiagPrivacyNote.Text = Localization.T(
            "Mọi dữ liệu chỉ được xử lý cục bộ trên máy, không gửi ra ngoài.",
            "All data is processed locally on your device. Nothing is sent to external servers.");
        RefreshDiagnosticsOverview();

        ValMonitorHeader.Text = Localization.T("CHỌN MÀN HÌNH", "SELECT MONITOR");
        ValAutoDetectCheck.Content = Localization.T("Tự nhận Valorant", "Auto detect Valorant");
        IdentifyMonitorsButton.Content = Localization.T("Nhận diện", "Identify");
        ScanDisplayButton.Content = Localization.T("Quét lại", "Rescan");
        ValDisplayLayoutNote.Text = Localization.T(
            "Chỉ áp dụng thay đổi cho màn hình được chọn trong cấu hình đa màn hình được hỗ trợ.",
            "Changes apply only to the selected display in supported multi-monitor configurations.");

        RefreshMiniModeUi();
        if (lastMonitorSnapshot != null)
            RenderMonitorPickerCards(lastMonitorSnapshot);
    }

    void RegisterMiniModeHotkeyOnInit()
    {
        if (hwnd == 0) return;
        canMiniModeHotkey = Native.RegisterHotKey(hwnd, MiniModeHotkey, miniModeBinding.RegisterModifiers, miniModeBinding.VirtualKey);
        if (!canMiniModeHotkey)
            AppLogger.Warn($"RegisterHotKey failed for mini mode shortcut {miniModeBinding.CanonicalText}");
    }

    void DisposeV14()
    {
        if (hwnd != 0 && canMiniModeHotkey)
        {
            Native.UnregisterHotKey(hwnd, MiniModeHotkey);
            canMiniModeHotkey = false;
        }
        miniModeSession?.Dispose();
        monitorIdentifyOverlay.Dispose();
    }

    void HandleMiniModeToggle()
    {
        if (miniModeSession == null) return;
        HideBackdrop("mini_mode_transition");
        ReleaseFocusModeForTransition("mini_mode_transition");
        miniModeErrorHint = null;

        if (miniModeSession.IsActive)
        {
            miniModeSession.Restore();
            RefreshMiniModeUi();
            ShowToast(Localization.T("Đã khôi phục cửa sổ game", "Game window restored"));
            return;
        }

        // Mutual exclusion with Wide View so two sessions never overwrite one window's snapshot.
        if (viewportChild != null || viewportBusy)
        {
            miniModeErrorHint = Localization.T(
                "Đang bật Khung rộng — hãy bấm Khôi phục trước khi bật Mini Mode.",
                "Wide View is active — click Restore before enabling Mini Mode.");
            RefreshMiniModeUi();
            ShowToast(miniModeErrorHint);
            return;
        }

        // Release Frame Hold safely if currently holding before resizing the window.
        if (frameHoldSession.CurrentStatus.State == FrameHoldState.Holding)
            frameHoldSession.EmergencyRestore();

        bool ok = miniModeSession.Activate();
        RefreshMiniModeUi();
        if (ok)
        {
            var st = miniModeSession.CurrentStatus;
            ShowToast(Localization.T(
                $"Đã bật Mini Mode ({st.ActualClientWidth}×{st.ActualClientHeight})",
                $"Mini Mode active ({st.ActualClientWidth}×{st.ActualClientHeight})"));
        }
        else if (miniModeSession.CurrentStatus.State == MiniModeState.Unavailable)
        {
            ShowToast(Localization.T("Chưa tìm thấy Play Together", "Play Together not running"));
        }
    }

    void MiniModeToggleClick(object sender, RoutedEventArgs e) => HandleMiniModeToggle();

    void MiniModeRestoreClick(object sender, RoutedEventArgs e)
    {
        if (miniModeSession == null) return;
        miniModeErrorHint = null;
        miniModeSession.Restore();
        RefreshMiniModeUi();
        ShowToast(Localization.T("Đã khôi phục cửa sổ game", "Game window restored"));
    }

    void MiniModePresetClick(object sender, RoutedEventArgs e)
    {
        if (miniModeSession == null || sender is not Button { Tag: string tag }) return;
        if (!Enum.TryParse<MiniModeSizePreset>(tag, ignoreCase: true, out var preset)) return;
        miniModeErrorHint = null;
        if (preset == MiniModeSizePreset.Custom)
        {
            MiniModeCustomRow.Visibility = Visibility.Visible;
            miniModeSession.SetSizePreset(MiniModeSizePreset.Custom);
        }
        else
        {
            MiniModeCustomRow.Visibility = Visibility.Collapsed;
            miniModeSession.SetSizePreset(preset);
        }
        RefreshMiniModeUi();
    }

    void MiniModeApplyCustomClick(object sender, RoutedEventArgs e)
    {
        if (miniModeSession == null) return;
        if (!int.TryParse(MiniModeCustomWidthInput.Text.Trim(), out int w) ||
            !int.TryParse(MiniModeCustomHeightInput.Text.Trim(), out int h))
        {
            miniModeErrorHint = Localization.T("Nhập chiều rộng và chiều cao hợp lệ.", "Enter valid width and height.");
            RefreshMiniModeUi();
            return;
        }
        if (MiniModePlacement.ValidateCustomSize(w, h) is { } err)
        {
            miniModeErrorHint = err;
            RefreshMiniModeUi();
            return;
        }
        miniModeErrorHint = null;
        miniModeSession.SetCustomSize(w, h);
        RefreshMiniModeUi();
    }

    void MiniModeAlwaysOnTopChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingMiniModeUi || miniModeSession == null) return;
        miniModeSession.SetAlwaysOnTop(MiniModeAlwaysOnTopCheck.IsChecked == true);
        RefreshMiniModeUi();
    }

    void MiniModeSmartSnapButtonClick(object sender, RoutedEventArgs e)
    {
        SmartSnapPopup.IsOpen = !SmartSnapPopup.IsOpen;
    }

    void SmartSnapCloseClick(object sender, RoutedEventArgs e)
    {
        SmartSnapPopup.IsOpen = false;
    }

    void SmartSnapPositionClick(object sender, RoutedEventArgs e)
    {
        if (miniModeSession == null || sender is not Button { Tag: string tag }) return;
        if (!Enum.TryParse<MiniModeSnapPosition>(tag, ignoreCase: true, out var pos)) return;
        ReleaseFocusModeForTransition("smart_snap_reposition");
        miniModeErrorHint = null;
        miniModeSession.SetSnapPosition(pos);
        RefreshMiniModeUi();
    }

    void SmartSnapMagneticChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingMiniModeUi || miniModeSession == null) return;
        miniModeSession.SetMagneticSnap(SmartSnapMagneticToggle.IsChecked == true);
        RefreshMiniModeUi();
    }

    void EditMiniModeHotkeyClick(object sender, RoutedEventArgs e) => ToggleHotkeyRecording(HotkeyTarget.MiniMode, EditMiniModeHotkeyButton);

    void ResetMiniModeHotkeyClick(object sender, RoutedEventArgs e) => SaveMiniModeHotkey(HotkeyBinding.DefaultMiniMode);

    void SaveMiniModeHotkey(HotkeyBinding candidate)
    {
        recordingHotkey = HotkeyTarget.None;
        if (candidate == toggleBinding || candidate == restoreBinding || candidate == frameHoldBinding || candidate == focusModeBinding)
        {
            string otherName = candidate == toggleBinding ? FooterToggleLabel.Text
                : candidate == restoreBinding ? FooterRestoreLabel.Text
                : candidate == frameHoldBinding ? SettingsFrameHoldKeyLabel.Text
                : SettingsFocusModeKeyLabel.Text;
            ShowHotkeyConflict(candidate, otherName);
            return;
        }

        if (hwnd != 0 && canMiniModeHotkey)
            Native.UnregisterHotKey(hwnd, MiniModeHotkey);

        bool registered = hwnd == 0 || Native.RegisterHotKey(hwnd, MiniModeHotkey, candidate.RegisterModifiers, candidate.VirtualKey);
        miniModeBinding = candidate;
        canMiniModeHotkey = registered;
        hotkeyValidationWarning = null;
        SaveCurrentSettings();
        ShowToast(registered
            ? Localization.T("Đã lưu phím tắt Mini Mode", "Mini Mode shortcut saved")
            : Localization.T("Không thể đăng ký phím tắt Mini Mode", "Could not register Mini Mode shortcut"));
        RefreshHotkeyFooter();
        RefreshMiniModeUi();
    }

    void RefreshMiniModeUi()
    {
        if (miniModeSession == null) return;
        var status = miniModeSession.CurrentStatus;
        var cfg = miniModeSession.Config;

        updatingMiniModeUi = true;
        MiniModeAlwaysOnTopCheck.IsChecked = cfg.AlwaysOnTop;
        SmartSnapMagneticToggle.IsChecked = cfg.MagneticSnap;
        updatingMiniModeUi = false;

        StyleMiniModeChipButton(SmartSnapTopLeftBtn, cfg.SnapPosition == MiniModeSnapPosition.TopLeft);
        StyleMiniModeChipButton(SmartSnapTopRightBtn, cfg.SnapPosition == MiniModeSnapPosition.TopRight);
        StyleMiniModeChipButton(SmartSnapCenterBtn, cfg.SnapPosition == MiniModeSnapPosition.Center);
        StyleMiniModeChipButton(SmartSnapBottomLeftBtn, cfg.SnapPosition == MiniModeSnapPosition.BottomLeft);
        StyleMiniModeChipButton(SmartSnapBottomRightBtn, cfg.SnapPosition == MiniModeSnapPosition.BottomRight);
        StyleMiniModeChipButton(SmartSnapLastPositionBtn, cfg.SnapPosition == MiniModeSnapPosition.LastPosition);

        StyleMiniModeChipButton(MiniModeSizeSmall, cfg.SizePreset == MiniModeSizePreset.Small);
        StyleMiniModeChipButton(MiniModeSizeMedium, cfg.SizePreset == MiniModeSizePreset.Medium);
        StyleMiniModeChipButton(MiniModeSizeLarge, cfg.SizePreset == MiniModeSizePreset.Large);
        StyleMiniModeChipButton(MiniModeSizeCustom, cfg.SizePreset == MiniModeSizePreset.Custom);
        MiniModeSizeCustomSub.Text = $"{cfg.CustomWidth} × {cfg.CustomHeight}";
        MiniModeCustomRow.Visibility = cfg.SizePreset == MiniModeSizePreset.Custom ? Visibility.Visible : Visibility.Collapsed;

        RenderFrameHoldKeycaps(MiniModeHotkeyPanel, miniModeBinding, minKeyWidth: 28);

        MiniModeRestoreButton.IsEnabled = status.IsActive;
        MiniModeToggleButton.Content = status.IsActive
            ? Localization.T("Tắt Mini Mode", "Exit Mini Mode")
            : Localization.T("Bật Mini Mode", "Enable Mini Mode");
        MiniModeToggleButton.Background = status.IsActive ? ActiveBg : Brush("#1E3A5F");
        MiniModeToggleButton.BorderBrush = status.IsActive ? ActiveCardBorder : Brush("#60A5FA");
        MiniModeToggleButton.Foreground = Brush("#F4F4F5");

        (string stateText, Brush dotBrush, Brush pillBg, Brush pillBorder, Brush textBrush) = status.State switch
        {
            MiniModeState.Active => (Localization.T("Đang thu nhỏ", "Active"), DotActive, PillActiveBg, PillActiveBorder, PillActiveText),
            MiniModeState.Unavailable => (Localization.T("Chưa mở game", "Unavailable"), DotMuted, Brush("#121821"), Brush("#2A3442"), DotMuted),
            MiniModeState.Error => (Localization.T("Lỗi", "Error"), DotError, Brush("#2A161B"), ErrorCardBorder, DotError),
            _ => (Localization.T("Sẵn sàng", "Ready"), DotReady, Brush("#121821"), Brush("#2A3442"), DotReady)
        };

        MiniModeStatusText.Text = stateText;
        MiniModeStatusDot.Fill = dotBrush;
        MiniModeStatusPill.Background = pillBg;
        MiniModeStatusPill.BorderBrush = pillBorder;
        MiniModeStatusText.Foreground = textBrush;
        MiniModeCard.BorderBrush = status.IsActive ? ActiveCardBorder : CardBorder;

        if (status.IsActive && status.ActualClientWidth > 0)
        {
            string pinTag = status.AlwaysOnTop
                ? Localization.T("Đã ghim", "Pinned")
                : Localization.T("Không ghim", "Unpinned");
            MiniModeActualSizeText.Text = $"{status.ActualClientWidth}×{status.ActualClientHeight} · {pinTag}";
            MiniModeActualSizeText.Visibility = Visibility.Visible;
        }
        else
        {
            MiniModeActualSizeText.Visibility = Visibility.Collapsed;
        }

        string? hint = miniModeErrorHint;
        if (hint == null && status.SizeMismatchWarning && !string.IsNullOrWhiteSpace(status.Message))
            hint = status.Message;
        else if (hint == null && status.State is MiniModeState.Unavailable or MiniModeState.Error && !string.IsNullOrWhiteSpace(status.Message))
            hint = status.Message;

        MiniModeHintText.Text = hint ?? "";
        MiniModeHintText.Visibility = string.IsNullOrEmpty(hint) ? Visibility.Collapsed : Visibility.Visible;

        if (trayMiniModeItem != null)
        {
            trayMiniModeItem.Text = status.IsActive
                ? Localization.T($"Khôi phục từ Mini Mode ({miniModeBinding.CanonicalText})", $"Restore from Mini Mode ({miniModeBinding.CanonicalText})")
                : Localization.T($"Bật Mini Mode ({miniModeBinding.CanonicalText})", $"Enable Mini Mode ({miniModeBinding.CanonicalText})");
        }
    }

    static void StyleMiniModeChipButton(Button btn, bool active)
    {
        btn.Background = active ? SegActiveBg : PresetBg;
        btn.BorderBrush = active ? SegActiveBorder : PresetBorder;
        btn.Foreground = active ? SegActiveText : SegInactiveText;
    }

    // ─────────────────────────────────────────────────────────────
    // Track B — Monitor Picker (Approved in v1.4 acceptance)
    // ─────────────────────────────────────────────────────────────

    MonitorPickerSnapshot RefreshMonitorPicker(DisplayModeSession.DisplayScanResult scan, bool applySavedSelection)
    {
        string? activeDevice = displayChild != null ? activeValDeviceName : null;
        string? stableKey = applySavedSelection ? savedValMonitorStableKey : (lastMonitorSnapshot?.SelectedMonitor?.StableKey ?? savedValMonitorStableKey);
        string? legacyDev = applySavedSelection ? savedValDeviceName : (lastMonitorSnapshot?.SelectedMonitor?.DeviceName ?? savedValDeviceName);

        var snapshot = monitorPickerService.Refresh(
            scan,
            savedStableKey: stableKey,
            legacyDeviceName: legacyDev,
            preferManualSelection: !valMonitorAutoDetect,
            activeSessionDeviceName: activeDevice);

        lastMonitorSnapshot = snapshot;
        RenderMonitorPickerCards(snapshot);
        return snapshot;
    }

    void RenderMonitorPickerCards(MonitorPickerSnapshot snapshot)
    {
        ValMonitorCardsPanel.Children.Clear();
        IdentifyMonitorsButton.IsEnabled = snapshot.ScanOk && snapshot.Monitors.Length > 0;

        foreach (var mon in snapshot.Monitors)
        {
            bool selected = mon.IsSelected;
            var card = new Border
            {
                Background = selected ? PresetSelectedBg : PresetBg,
                BorderBrush = selected ? PresetSelectedBorder : PresetBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(8),
                Padding = new Thickness(10, 7, 10, 7),
                Margin = new Thickness(0, 0, 0, 6),
                Cursor = Cursors.Hand
            };

            var root = new Grid();
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = new GridLength(1, GridUnitType.Star) });
            root.ColumnDefinitions.Add(new ColumnDefinition { Width = GridLength.Auto });

            var numBadge = new Border
            {
                Width = 24,
                Height = 24,
                CornerRadius = new CornerRadius(6),
                Background = selected ? Brush("#273A4F") : Brush("#161B22"),
                BorderBrush = selected ? Brush("#7594B7") : Brush("#2A3442"),
                BorderThickness = new Thickness(1),
                Margin = new Thickness(0, 0, 9, 0),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = mon.DisplayNumber.ToString(),
                    FontSize = 11.5,
                    FontWeight = FontWeights.Bold,
                    Foreground = selected ? Brush("#F4F4F5") : Brush("#949CAD"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            };
            Grid.SetColumn(numBadge, 0);
            root.Children.Add(numBadge);

            var infoStack = new StackPanel { VerticalAlignment = VerticalAlignment.Center };
            infoStack.Children.Add(new TextBlock
            {
                Text = mon.DisplayName,
                FontSize = 12.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = Brush("#F4F4F5"),
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            infoStack.Children.Add(new TextBlock
            {
                Text = $"{mon.CurrentWidth}×{mon.CurrentHeight} @ {mon.CurrentHz} Hz",
                FontSize = 11,
                Foreground = Brush("#949CAD"),
                Margin = new Thickness(0, 1, 0, 0)
            });
            Grid.SetColumn(infoStack, 1);
            root.Children.Add(infoStack);

            var badges = new WrapPanel { Orientation = Orientation.Horizontal, VerticalAlignment = VerticalAlignment.Center, Margin = new Thickness(6, 0, 0, 0) };
            badges.Children.Add(BuildMonitorBadge(
                mon.IsPrimary ? Localization.T("Chính", "Primary") : Localization.T("Phụ", "Secondary"),
                Brush("#121821"), Brush("#2A3442"), Brush("#949CAD")));
            if (mon.ValorantDetected)
            {
                badges.Children.Add(BuildMonitorBadge(
                    Localization.T("Valorant", "Valorant"),
                    Brush("#2A161B"), Brush("#5C2832"), Brush("#FDA4AF")));
            }
            if (mon.IsActiveSessionMonitor)
            {
                badges.Children.Add(BuildMonitorBadge(
                    Localization.T("Đang chạy", "Active"),
                    PillActiveBg, PillActiveBorder, PillActiveText));
            }
            else if (selected)
            {
                badges.Children.Add(BuildMonitorBadge(
                    Localization.T("Đang chọn", "Selected"),
                    Brush("#182534"), Brush("#4C6989"), Brush("#A8C5E5")));
            }
            Grid.SetColumn(badges, 2);
            root.Children.Add(badges);

            card.Child = root;
            var captured = mon;
            card.MouseLeftButtonUp += (_, _) => SelectMonitorFromCard(captured);
            ValMonitorCardsPanel.Children.Add(card);
        }

        string? warning = null;
        if (snapshot.HasValorantMismatch)
            warning = Localization.T(snapshot.MismatchWarningVi ?? "", snapshot.MismatchWarningEn ?? "");
        else if (snapshot.SavedMonitorDisconnected)
            warning = Localization.T(
                "Màn hình đã lưu trước đó đã ngắt kết nối — đã tự chuyển về màn hình chính.",
                "Your previously saved monitor was disconnected — fell back to the primary monitor.");

        ValMonitorWarningText.Text = warning ?? "";
        ValMonitorWarningBanner.Visibility = string.IsNullOrWhiteSpace(warning) ? Visibility.Collapsed : Visibility.Visible;

        RenderMultiMonitorLayout(snapshot);
    }

    void RenderMultiMonitorLayout(MonitorPickerSnapshot snapshot)
    {
        if (!snapshot.ScanOk || snapshot.Monitors.Length < 2)
        {
            ValDisplayLayoutCard.Visibility = Visibility.Collapsed;
            ValDisplayLayoutCanvas.Children.Clear();
            return;
        }

        ValDisplayLayoutCard.Visibility = Visibility.Visible;
        ValDisplayLayoutHeader.Text = Localization.T(
            $"SƠ ĐỒ MÀN HÌNH ({snapshot.Monitors.Length} màn hình)",
            $"DISPLAY ARRANGEMENT ({snapshot.Monitors.Length} displays)");
        ValDisplayLayoutCanvas.Children.Clear();

        int minX = snapshot.Monitors.Min(m => m.PositionX);
        int minY = snapshot.Monitors.Min(m => m.PositionY);
        int maxX = snapshot.Monitors.Max(m => m.PositionX + Math.Max(1, m.CurrentWidth));
        int maxY = snapshot.Monitors.Max(m => m.PositionY + Math.Max(1, m.CurrentHeight));
        double totalW = Math.Max(1, maxX - minX);
        double totalH = Math.Max(1, maxY - minY);

        double canvasW = ValDisplayLayoutCanvas.ActualWidth > 120 ? ValDisplayLayoutCanvas.ActualWidth : 460;
        double canvasH = ValDisplayLayoutCanvas.Height;
        double scale = Math.Min((canvasW - 16) / totalW, (canvasH - 12) / totalH);
        double offsetX = (canvasW - totalW * scale) / 2.0;
        double offsetY = (canvasH - totalH * scale) / 2.0;

        foreach (var mon in snapshot.Monitors)
        {
            double x = offsetX + (mon.PositionX - minX) * scale;
            double y = offsetY + (mon.PositionY - minY) * scale;
            double w = Math.Max(86, mon.CurrentWidth * scale - 4);
            double h = Math.Max(56, mon.CurrentHeight * scale - 4);
            bool selected = mon.IsSelected;

            var tile = new Border
            {
                Width = w,
                Height = h,
                Background = selected ? PresetSelectedBg : PresetBg,
                BorderBrush = selected ? PresetSelectedBorder : PresetBorder,
                BorderThickness = new Thickness(selected ? 1.5 : 1),
                CornerRadius = new CornerRadius(7),
                Padding = new Thickness(6, 4, 6, 4),
                Cursor = Cursors.Hand
            };

            var content = new StackPanel { VerticalAlignment = VerticalAlignment.Center, HorizontalAlignment = HorizontalAlignment.Center };
            string topLine = mon.ValorantDetected ? $"#{mon.DisplayNumber} · VAL" : $"#{mon.DisplayNumber}";
            content.Children.Add(new TextBlock
            {
                Text = topLine,
                FontSize = 11.5,
                FontWeight = FontWeights.Bold,
                Foreground = selected ? Brush("#F4F4F5") : Brush("#C5D1DE"),
                HorizontalAlignment = HorizontalAlignment.Center
            });
            content.Children.Add(new TextBlock
            {
                Text = $"{mon.CurrentWidth}×{mon.CurrentHeight} @ {mon.CurrentHz} Hz",
                FontSize = 9.5,
                Foreground = selected ? Brush("#A8C5E5") : Brush("#949CAD"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });
            string role = mon.IsPrimary ? Localization.T("Chính", "Primary") : Localization.T("Phụ", "Secondary");
            if (selected) role += " · " + Localization.T("Đang chọn", "Selected");
            content.Children.Add(new TextBlock
            {
                Text = role,
                FontSize = 9,
                Foreground = selected ? Brush("#5EEAD4") : Brush("#788596"),
                HorizontalAlignment = HorizontalAlignment.Center,
                TextTrimming = TextTrimming.CharacterEllipsis
            });

            tile.Child = content;
            var captured = mon;
            tile.MouseLeftButtonUp += (_, _) => SelectMonitorFromCard(captured);
            Canvas.SetLeft(tile, x);
            Canvas.SetTop(tile, y);
            ValDisplayLayoutCanvas.Children.Add(tile);
        }
    }

    void RefreshDiagnosticsOverview()
    {
        string unknown = Localization.T("Không xác định", "Unknown");
        DiagValApp.Text = $"v{AppLogger.AppVersion} (Obsidian Edition)";

        var osVer = Environment.OSVersion.Version;
        string winName = osVer.Build >= 22000 ? "Windows 11" : osVer.Major >= 10 ? "Windows 10" : $"Windows {osVer.Major}.{osVer.Minor}";
        string arch = System.Runtime.InteropServices.RuntimeInformation.OSArchitecture.ToString().ToLowerInvariant();
        DiagValOs.Text = $"{winName} (Build {osVer.Build})";
        DiagValArch.Text = $"{arch} ({(Environment.Is64BitOperatingSystem ? "64-bit" : "32-bit")})";

        DiagValGpu.Text = !string.IsNullOrWhiteSpace(gpuInfo?.AdapterName) ? gpuInfo.AdapterName : unknown;

        if (lastScan is { Ok: true, Monitors.Length: > 0 })
        {
            int count = lastScan.Monitors.Length;
            DiagValDisplays.Text = Localization.T($"{count} màn hình đang hoạt động", $"{count} active display{(count > 1 ? "s" : "")}");
            var primary = lastScan.Monitors.FirstOrDefault(m => m.IsPrimary) ?? lastScan.Monitors[0];
            DiagValRes.Text = $"{primary.CurrentWidth} × {primary.CurrentHeight} @ {primary.CurrentHz} Hz";
        }
        else
        {
            DiagValDisplays.Text = unknown;
            DiagValRes.Text = unknown;
        }
    }

    static Border BuildMonitorBadge(string text, Brush bg, Brush border, Brush fg) => new()
    {
        Background = bg,
        BorderBrush = border,
        BorderThickness = new Thickness(1),
        CornerRadius = new CornerRadius(9),
        Padding = new Thickness(7, 1.5, 7, 1.5),
        Margin = new Thickness(4, 1, 0, 1),
        Child = new TextBlock { Text = text, FontSize = 10, FontWeight = FontWeights.SemiBold, Foreground = fg }
    };

    void SelectMonitorFromCard(MonitorPickerItem item)
    {
        if (lastScan == null || !lastScan.Ok) return;
        valMonitorAutoDetect = false;
        updatingMonitorPickerUi = true;
        ValAutoDetectCheck.IsChecked = false;
        updatingMonitorPickerUi = false;

        savedValMonitorStableKey = item.StableKey;
        savedValDeviceName = item.DeviceName;

        var snapshot = RefreshMonitorPicker(lastScan, applySavedSelection: true);
        SyncValMonitorComboFromSnapshot(snapshot, applySavedSelection: false);
        SaveCurrentSettings(valDeviceName: item.DeviceName);
        displayError = null;
        displayNotice = null;
        displayNoticeTitle = null;
        displayNoticeKind = DisplayNoticeKind.None;
        Refresh();
    }

    void ValAutoDetectChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingMonitorPickerUi) return;
        valMonitorAutoDetect = ValAutoDetectCheck.IsChecked == true;
        if (lastScan != null && lastScan.Ok)
        {
            var snapshot = RefreshMonitorPicker(lastScan, applySavedSelection: true);
            SyncValMonitorComboFromSnapshot(snapshot, applySavedSelection: false);
        }
        SaveCurrentSettings();
        Refresh();
    }

    void IdentifyMonitorsClick(object sender, RoutedEventArgs e)
    {
        if (lastScan == null || !lastScan.Ok)
            ScanDisplay(applySavedSelection: false);
        if (lastMonitorSnapshot is { ScanOk: true, Monitors.Length: > 0 })
            monitorIdentifyOverlay.ShowIdentify(lastMonitorSnapshot.Monitors);
    }

    void SyncValMonitorComboFromSnapshot(MonitorPickerSnapshot snapshot, bool applySavedSelection)
    {
        if (snapshot.SelectedMonitor == null || ValMonitorCombo.ItemsSource is not IEnumerable<MonitorComboItem> items) return;
        var prevRes = ValResCombo.SelectedItem as ResComboItem;
        var prevHz = ValHzCombo.SelectedItem as HzComboItem;
        var match = items.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, snapshot.SelectedMonitor.DeviceName, StringComparison.OrdinalIgnoreCase));
        if (match == null) return;
        updatingCombos = true;
        ValMonitorCombo.SelectedItem = match;
        updatingCombos = false;
        PopulateMonitorModes(match.Monitor, applySavedSelection, prevRes, prevHz);
    }

    void HandleDisplayTopologyChanged()
    {
        AppLogger.Info("WM_DISPLAYCHANGE received — refreshing monitor picker");
        ScanDisplay(applySavedSelection: false);
        Refresh();
    }

    void PollMonitorPickerOnTick()
    {
        if (ModeTabs.SelectedIndex != 1 || lastScan == null || !lastScan.Ok || tickCounter % 8 != 0) return;
        var prevSelected = lastMonitorSnapshot?.SelectedMonitor?.DeviceName;
        var prevVal = lastMonitorSnapshot?.Valorant.DeviceName;
        var prevMismatch = lastMonitorSnapshot?.HasValorantMismatch ?? false;

        var snapshot = RefreshMonitorPicker(lastScan, applySavedSelection: false);
        if (snapshot.SelectedMonitor?.DeviceName != prevSelected)
            SyncValMonitorComboFromSnapshot(snapshot, applySavedSelection: false);
        else if (snapshot.Valorant.DeviceName != prevVal || snapshot.HasValorantMismatch != prevMismatch)
            RenderMonitorPickerCards(snapshot);
    }

    static int RunV14SelfCheck()
    {
        MiniModePlacement.RunSelfCheck();
        MonitorPickerService.RunSelfCheck();
        Console.WriteLine("V14_SELF_CHECK_OK");
        return 0;
    }
}
