using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using PTViewScale.MiniView;
using PTViewScale.MonitorPicker;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow
{
    const int MiniViewHotkey = 3;
    const int WmDisplayChange = 0x007E;

    HotkeyBinding miniViewBinding = HotkeyBinding.DefaultMiniView;
    bool canMiniViewHotkey;
    MiniViewSession? miniViewSession;
    Forms.ToolStripMenuItem? trayMiniViewItem;
    Forms.ToolStripMenuItem? trayDisableClickThroughItem;

    readonly MonitorPickerService monitorPickerService = new();
    readonly MonitorIdentifyOverlayManager monitorIdentifyOverlay = new();
    MonitorPickerSnapshot? lastMonitorSnapshot;
    string? savedValMonitorStableKey;
    bool valMonitorAutoDetect = true;
    bool updatingMiniViewUi;
    bool updatingMonitorPickerUi;

    void InitializeV14(ViewportSession.SavedSettings saved)
    {
        miniViewBinding = HotkeyBinding.NormalizeMiniView(saved.MiniViewHotkey, toggleBinding, restoreBinding, frameHoldBinding);
        savedValMonitorStableKey = saved.ValMonitorStableKey;
        valMonitorAutoDetect = !string.Equals(saved.ValMonitorSelectionMode, "Manual", StringComparison.OrdinalIgnoreCase);

        updatingMonitorPickerUi = true;
        ValAutoDetectCheck.IsChecked = valMonitorAutoDetect;
        updatingMonitorPickerUi = false;

        var preset = Enum.TryParse<MiniViewSizePreset>(saved.MiniViewSizePreset, ignoreCase: true, out var parsedPreset)
            ? parsedPreset
            : MiniViewSizePreset.Medium;
        var opacity = saved.MiniViewOpacity switch
        {
            50 => MiniViewOpacity.Percent50,
            75 => MiniViewOpacity.Percent75,
            _ => MiniViewOpacity.Percent100
        };

        miniViewSession = new MiniViewSession();
        miniViewSession.UpdateConfig(new MiniViewConfig(
            SizePreset: preset,
            AlwaysOnTop: saved.MiniViewAlwaysOnTop,
            ClickThrough: saved.MiniViewClickThrough,
            Opacity: opacity,
            SavedLeft: saved.MiniViewLeft,
            SavedTop: saved.MiniViewTop,
            CustomWidth: saved.MiniViewCustomWidth,
            CustomHeight: saved.MiniViewCustomHeight));
        miniViewSession.StatusChanged += (_, _) => Dispatcher.BeginInvoke(RefreshMiniViewUi);
        miniViewSession.ConfigChanged += (_, _) => Dispatcher.BeginInvoke(() =>
        {
            RefreshMiniViewUi();
            if (!initializing) SaveCurrentSettings();
        });

        trayMiniViewItem = new Forms.ToolStripMenuItem("Mini View", null, (_, _) => Dispatcher.BeginInvoke(HandleMiniViewToggle));
        trayDisableClickThroughItem = new Forms.ToolStripMenuItem("Disable Click-through", null, (_, _) => Dispatcher.BeginInvoke(DisableMiniViewClickThrough))
        {
            Visible = false
        };
        int insertIndex = trayMenu.Items.IndexOf(trayRestoreItem);
        if (insertIndex >= 0)
        {
            trayMenu.Items.Insert(insertIndex + 1, trayMiniViewItem);
            trayMenu.Items.Insert(insertIndex + 2, trayDisableClickThroughItem);
        }
    }

    void ApplyLanguageV14()
    {
        MiniViewHeader.Text = "Mini View";
        MiniViewSubtitle.Text = Localization.T(
            "Cửa sổ nổi xem trực tiếp Play Together qua DWM.",
            "Floating live preview of Play Together via DWM.");
        MiniViewSizeLabel.Text = Localization.T("KÍCH THƯỚC", "SIZE");
        MiniViewSizeSmall.Content = Localization.T("Nhỏ", "Small");
        MiniViewSizeSmall.ToolTip = "320 × 180";
        MiniViewSizeMedium.Content = Localization.T("Vừa", "Medium");
        MiniViewSizeMedium.ToolTip = "480 × 270";
        MiniViewSizeLarge.Content = Localization.T("Lớn", "Large");
        MiniViewSizeLarge.ToolTip = "640 × 360";
        MiniViewOpacityLabel.Text = Localization.T("ĐỘ MỜ", "OPACITY");
        MiniViewAlwaysOnTopCheck.Content = Localization.T("Luôn nổi", "Always on top");
        MiniViewClickThroughCheck.Content = Localization.T("Xuyên chuột", "Click-through");
        MiniViewReturnButton.Content = Localization.T("Về game", "Return to game");
        SettingsMiniViewKeyLabel.Text = Localization.T("Phím tắt Mini View", "Mini View Hotkey");
        SettingsMiniViewKeyHint.Text = Localization.T(
            "Bật hoặc tắt cửa sổ nổi Mini View cho Play Together.",
            "Toggle the floating Mini View preview for Play Together.");
        ResetMiniViewHotkeyButton.Content = Localization.T("Đặt lại mặc định", "Reset to Default");

        ValMonitorHeader.Text = Localization.T("CHỌN MÀN HÌNH", "SELECT MONITOR");
        ValAutoDetectCheck.Content = Localization.T("Tự nhận Valorant", "Auto detect Valorant");
        IdentifyMonitorsButton.Content = Localization.T("Nhận diện", "Identify");
        ScanDisplayButton.Content = Localization.T("Quét lại", "Rescan");

        RefreshMiniViewUi();
        if (lastMonitorSnapshot != null)
            RenderMonitorPickerCards(lastMonitorSnapshot);
    }

    void RegisterMiniViewHotkeyOnInit()
    {
        if (hwnd == 0) return;
        canMiniViewHotkey = Native.RegisterHotKey(hwnd, MiniViewHotkey, miniViewBinding.RegisterModifiers, miniViewBinding.VirtualKey);
        if (!canMiniViewHotkey)
            AppLogger.Warn($"RegisterHotKey failed for mini view shortcut {miniViewBinding.CanonicalText}");
    }

    void DisposeV14()
    {
        if (hwnd != 0 && canMiniViewHotkey)
        {
            Native.UnregisterHotKey(hwnd, MiniViewHotkey);
            canMiniViewHotkey = false;
        }
        miniViewSession?.Dispose();
        monitorIdentifyOverlay.Dispose();
    }

    void HandleMiniViewToggle()
    {
        if (miniViewSession == null) return;
        bool opened = miniViewSession.Toggle();
        RefreshMiniViewUi();
        if (opened)
            ShowToast(Localization.T("Đã mở Mini View", "Mini View opened"));
        else if (miniViewSession.CurrentStatus.State == MiniViewState.Unavailable)
            ShowToast(Localization.T("Chưa tìm thấy Play Together", "Play Together not running"));
    }

    void MiniViewToggleClick(object sender, RoutedEventArgs e) => HandleMiniViewToggle();

    void MiniViewPresetClick(object sender, RoutedEventArgs e)
    {
        if (miniViewSession == null || sender is not Button { Tag: string tag }) return;
        if (!Enum.TryParse<MiniViewSizePreset>(tag, ignoreCase: true, out var preset)) return;
        miniViewSession.SetSizePreset(preset);
        RefreshMiniViewUi();
    }

    void MiniViewOpacityClick(object sender, RoutedEventArgs e)
    {
        if (miniViewSession == null || sender is not Button { Tag: string tag } || !int.TryParse(tag, out int pct)) return;
        var opacity = pct switch
        {
            50 => MiniViewOpacity.Percent50,
            75 => MiniViewOpacity.Percent75,
            _ => MiniViewOpacity.Percent100
        };
        miniViewSession.SetOpacity(opacity);
        RefreshMiniViewUi();
    }

    void MiniViewOptionChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingMiniViewUi || miniViewSession == null) return;
        miniViewSession.UpdateConfig(miniViewSession.Config with
        {
            AlwaysOnTop = MiniViewAlwaysOnTopCheck.IsChecked == true,
            ClickThrough = MiniViewClickThroughCheck.IsChecked == true
        });
        RefreshMiniViewUi();
    }

    void MiniViewReturnClick(object sender, RoutedEventArgs e)
    {
        if (miniViewSession == null) return;
        if (!miniViewSession.ReturnToGame())
            ShowToast(Localization.T("Chưa tìm thấy Play Together", "Play Together not running"));
    }

    void DisableMiniViewClickThrough()
    {
        if (miniViewSession == null) return;
        miniViewSession.SetClickThrough(false);
        RefreshMiniViewUi();
        ShowToast(Localization.T("Đã tắt xuyên chuột Mini View", "Mini View click-through disabled"));
    }

    void EditMiniViewHotkeyClick(object sender, RoutedEventArgs e) => ToggleHotkeyRecording(HotkeyTarget.MiniView, EditMiniViewHotkeyButton);

    void ResetMiniViewHotkeyClick(object sender, RoutedEventArgs e) => SaveMiniViewHotkey(HotkeyBinding.DefaultMiniView);

    void SaveMiniViewHotkey(HotkeyBinding candidate)
    {
        recordingHotkey = HotkeyTarget.None;
        if (candidate == toggleBinding || candidate == restoreBinding || candidate == frameHoldBinding)
        {
            string otherName = candidate == toggleBinding ? FooterToggleLabel.Text
                : candidate == restoreBinding ? FooterRestoreLabel.Text
                : SettingsFrameHoldKeyLabel.Text;
            ShowHotkeyConflict(candidate, otherName);
            return;
        }

        if (hwnd != 0 && canMiniViewHotkey)
            Native.UnregisterHotKey(hwnd, MiniViewHotkey);

        bool registered = hwnd == 0 || Native.RegisterHotKey(hwnd, MiniViewHotkey, candidate.RegisterModifiers, candidate.VirtualKey);
        miniViewBinding = candidate;
        canMiniViewHotkey = registered;
        hotkeyValidationWarning = null;
        SaveCurrentSettings();
        ShowToast(registered
            ? Localization.T("Đã lưu phím tắt Mini View", "Mini View shortcut saved")
            : Localization.T("Không thể đăng ký phím tắt Mini View", "Could not register Mini View shortcut"));
        RefreshHotkeyFooter();
        RefreshMiniViewUi();
    }

    void RefreshMiniViewUi()
    {
        if (miniViewSession == null) return;
        var status = miniViewSession.CurrentStatus;
        var cfg = miniViewSession.Config;

        updatingMiniViewUi = true;
        MiniViewAlwaysOnTopCheck.IsChecked = cfg.AlwaysOnTop;
        MiniViewClickThroughCheck.IsChecked = cfg.ClickThrough;
        updatingMiniViewUi = false;

        StyleMiniViewChipButton(MiniViewSizeSmall, cfg.SizePreset == MiniViewSizePreset.Small);
        StyleMiniViewChipButton(MiniViewSizeMedium, cfg.SizePreset == MiniViewSizePreset.Medium);
        StyleMiniViewChipButton(MiniViewSizeLarge, cfg.SizePreset == MiniViewSizePreset.Large);
        StyleMiniViewChipButton(MiniViewOpacity50, cfg.Opacity == MiniViewOpacity.Percent50);
        StyleMiniViewChipButton(MiniViewOpacity75, cfg.Opacity == MiniViewOpacity.Percent75);
        StyleMiniViewChipButton(MiniViewOpacity100, cfg.Opacity == MiniViewOpacity.Percent100);

        MiniViewHotkeyChip.Text = miniViewBinding.CanonicalText;
        MiniViewToggleButton.Content = status.IsOpen
            ? Localization.T("Đóng Mini View", "Close Mini View")
            : Localization.T("Mở Mini View", "Open Mini View");
        MiniViewReturnButton.IsEnabled = status.TargetHwnd != 0 || status.IsOpen;

        (string stateText, Brush dotBrush, Brush pillBg, Brush pillBorder, Brush textBrush) = status.State switch
        {
            MiniViewState.Live => (Localization.T("Đang live", "Live"), DotActive, PillActiveBg, PillActiveBorder, PillActiveText),
            MiniViewState.Paused => (Localization.T("Tạm dừng", "Paused"), DotWarn, PillWarnBg, PillWarnBorder, PillWarnText),
            MiniViewState.Unavailable => (Localization.T("Chưa mở game", "Unavailable"), DotMuted, Brush("#121821"), Brush("#2A3442"), DotMuted),
            MiniViewState.Error => (Localization.T("Lỗi", "Error"), DotError, Brush("#2A161B"), ErrorCardBorder, DotError),
            MiniViewState.Disabled => (Localization.T("Đã tắt", "Disabled"), DotMuted, Brush("#121821"), Brush("#2A3442"), DotMuted),
            _ => (Localization.T("Sẵn sàng", "Ready"), DotReady, Brush("#121821"), Brush("#2A3442"), DotReady)
        };

        MiniViewStatusText.Text = stateText;
        MiniViewStatusDot.Fill = dotBrush;
        MiniViewStatusPill.Background = pillBg;
        MiniViewStatusPill.BorderBrush = pillBorder;
        MiniViewStatusText.Foreground = textBrush;

        string? hint = null;
        if (status.IsOpen && cfg.ClickThrough)
        {
            hint = Localization.T(
                $"Đang bật xuyên chuột. Bỏ chọn ở đây, dùng khay hệ thống hoặc nhấn {miniViewBinding.CanonicalText} để tắt.",
                $"Click-through is active. Uncheck here, use tray menu, or press {miniViewBinding.CanonicalText} to exit.");
        }
        else if (status.State == MiniViewState.Paused)
        {
            hint = Localization.T(
                "Play Together đang thu nhỏ — bấm 'Về game' để khôi phục khung hình live.",
                "Play Together is minimized — click 'Return to game' to resume live preview.");
        }
        else if (status.State is MiniViewState.Unavailable or MiniViewState.Error && !string.IsNullOrWhiteSpace(status.Message))
        {
            hint = status.ReasonCode == "target_not_found"
                ? Localization.T("Mở Play Together (Steam) rồi bấm Mở Mini View.", "Launch Play Together (Steam), then open Mini View.")
                : status.Message;
        }

        MiniViewHintText.Text = hint ?? "";
        MiniViewHintText.Visibility = string.IsNullOrEmpty(hint) ? Visibility.Collapsed : Visibility.Visible;

        if (trayMiniViewItem != null)
        {
            trayMiniViewItem.Text = status.IsOpen
                ? Localization.T($"Đóng Mini View ({miniViewBinding.CanonicalText})", $"Close Mini View ({miniViewBinding.CanonicalText})")
                : Localization.T($"Mở Mini View ({miniViewBinding.CanonicalText})", $"Open Mini View ({miniViewBinding.CanonicalText})");
        }
        if (trayDisableClickThroughItem != null)
        {
            trayDisableClickThroughItem.Text = Localization.T("Tắt xuyên chuột Mini View", "Disable Mini View click-through");
            trayDisableClickThroughItem.Visible = status.IsOpen && cfg.ClickThrough;
        }
    }

    static void StyleMiniViewChipButton(Button btn, bool active)
    {
        btn.Background = active ? SegActiveBg : PresetBg;
        btn.BorderBrush = active ? SegActiveBorder : PresetBorder;
        btn.Foreground = active ? SegActiveText : SegInactiveText;
    }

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
        MiniViewPlacement.RunSelfCheck();
        MonitorPickerService.RunSelfCheck();
        Console.WriteLine("V14_SELF_CHECK_OK");
        return 0;
    }
}
