using System.Diagnostics;
using System.IO;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Media;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow
{
    sealed record CustomWindowComboItem(CandidateWindow Window, string Label, string TitleText, string SubtitleText, ImageSource? IconSource)
    {
        public override string ToString() => Label;
    }

    static readonly Dictionary<string, ImageSource?> ProcessIconCache = new(StringComparer.OrdinalIgnoreCase);

    void InitializeV11()
    {
        RenderPtProfiles();
        RenderValProfiles();
        UpdateCustomModeButtons();
    }

    void UpdateGpuUi()
    {
        ValGpuNameText.Text = Localization.GpuScaling.DetectedGpu(gpuInfo.AdapterName);
        ValGpuGuideText.Text = gpuInfo.Vendor switch
        {
            GpuVendor.Nvidia => Localization.GpuScaling.NvidiaGuide,
            GpuVendor.Amd => Localization.GpuScaling.AmdGuide,
            GpuVendor.Intel => Localization.GpuScaling.IntelGuide,
            _ => Localization.GpuScaling.UnknownGuide
        };
        OpenGpuPanelButton.Visibility = gpuInfo.CanOpenControlPanel ? Visibility.Visible : Visibility.Collapsed;
        OpenGpuPanelButton.Content = gpuInfo.Vendor switch
        {
            GpuVendor.Nvidia => Localization.GpuScaling.OpenNamedPanel("NVIDIA Control Panel"),
            GpuVendor.Amd => Localization.GpuScaling.OpenNamedPanel("AMD Software"),
            GpuVendor.Intel => Localization.GpuScaling.OpenNamedPanel("Intel Graphics"),
            _ => Localization.GpuScaling.OpenPanelButton
        };
    }

    void ApplyLanguageV11()
    {
        TabPtLabel.Text = "Play Together";
        TabValLabel.Text = "Valorant";
        TabCustomLabel.Text = Localization.CustomGame.TabTitle;
        AutomationProperties.SetName(TabCustomGame, Localization.CustomGame.TabTitle);

        FrameHoldHeader.Text = Localization.T("Giữ khung hình", "Frame Hold");
        FrameHoldSubtitle.Text = Localization.T(
            "Giữ và tiếp tục khung hình bằng phím tắt khi game đang ở chế độ cửa sổ.",
            "Hold and resume the frame with a hotkey while the game is in windowed mode.");
        FrameHoldKeyLabel.Text = Localization.T("PHÍM TẮT", "HOTKEY");
        FrameHoldStatusLabel.Text = Localization.T("TRẠNG THÁI", "STATUS");
        FrameHoldRestoreLabel.Text = Localization.T("KHÔI PHỤC KHẨN CẤP", "EMERGENCY RESTORE");
        FrameHoldResumeHint.Text = Localization.T("Bấm phím tắt lần nữa để tiếp tục.", "Press the hotkey again to resume.");
        SettingsFrameHoldEnableLabel.Text = Localization.T("Bật giữ khung hình", "Enable Frame Hold");
        SettingsFrameHoldKeyLabel.Text = Localization.T("Phím tắt giữ khung hình", "Frame Hold Hotkey");
        ResetFrameHoldHotkeyButton.Content = "↺";
        ResetFrameHoldHotkeyButton.ToolTip = Localization.T("Đặt lại mặc định", "Reset to Default");
        RefreshFrameHoldStatus();

        PtSaveProfileText.Text = Localization.T("Lưu preset", "Save preset");
        ValSaveProfileText.Text = Localization.T("Lưu", "Save");
        PtProfileNameInput.ToolTip = Localization.Profiles.NamePlaceholder;
        ValProfileNameInput.ToolTip = Localization.Profiles.NamePlaceholder;
        AutomationProperties.SetName(PtProfileNameInput, Localization.Profiles.NamePrompt);
        AutomationProperties.SetName(ValProfileNameInput, Localization.Profiles.NamePrompt);

        UpdateGpuUi();

        CustomWindowHeader.Text = customWindows.Count > 0
            ? Localization.T($"CỬA SỔ ĐANG CHẠY ({customWindows.Count})", $"RUNNING WINDOWS ({customWindows.Count})")
            : Localization.CustomGame.WindowHeader;
        ScanWindowsButton.Content = new System.Windows.Shapes.Path { Data = System.Windows.Media.Geometry.Parse("M 14,3 L 14,7 L 10,7 M 14,7 A 6,6 0 0 0 3,5 M 2,13 L 2,9 L 6,9 M 2,9 A 6,6 0 0 0 13,11"), Stroke = System.Windows.Media.Brushes.LightSteelBlue, StrokeThickness = 1.5, Width = 14, Height = 14, Stretch = System.Windows.Media.Stretch.Uniform };
        CustomWindowPlaceholder.Text = Localization.T(
            "Không tìm thấy cửa sổ đang chạy. Hãy mở game rồi quét lại.",
            "No available windows found. Open your game and refresh the list.");
        ScanWindowsButton.ToolTip = Localization.T("Quét cửa sổ", "Scan windows");
        AutomationProperties.SetName(CustomWindowCombo, Localization.CustomGame.SelectPlaceholder);
        CustomAdminWarningText.Text = Localization.CustomGame.AdminWarning;
        CustomModeHeader.Text = Localization.CustomGame.ModeHeader;
        CustomModeBorderlessButton.Content = Localization.CustomGame.ModeBorderless;
        CustomModeDisplayButton.Content = Localization.CustomGame.ModeDisplay;
        CustomBorderlessHintText.Text = Localization.CustomGame.ModeBorderlessHint;
        AutomationProperties.SetName(CustomWidthInput, Localization.T("Chiều rộng tùy chỉnh", "Custom width"));
        AutomationProperties.SetName(CustomHeightInput, Localization.T("Chiều cao tùy chỉnh", "Custom height"));
        AutomationProperties.SetName(CustomMonitorCombo, Localization.T("Chọn màn hình", "Select display"));
        CustomResHeader.Text = Localization.T("Độ phân giải", "Resolution");
        AutomationProperties.SetName(CustomResCombo, Localization.T("Độ phân giải", "Resolution"));
        CustomHzHeader.Text = Localization.T("Tần số quét", "Refresh rate");
        AutomationProperties.SetName(CustomHzCombo, Localization.T("Tần số quét", "Refresh rate"));
        CustomAutoRestoreOnExit.Content = Localization.CustomGame.AutoRestoreOnExit;
        CustomConfirmButton.Content = Localization.T("Giữ cấu hình", "Keep changes");
        CustomRevertButton.Content = Localization.T("Hoàn tác ngay", "Revert now");
        CustomApplyButton.Content = Localization.Obsidian.BottomApply;
        CustomRestoreButton.Content = Localization.Obsidian.BottomRestore;
        CustomPreviewHeading.Text = Localization.Obsidian.CustomPreviewHeader;
        CustomEmptyTitle.Text = Localization.Obsidian.CustomEmptyTitle;
        CustomEmptySubtitle.Text = Localization.T("Mở game hoặc ứng dụng rồi quét lại", "Open a game or app and scan again");
        CustomEmptyRescanButton.Content = Localization.T("Quét cửa sổ", "Scan windows");
        CustomMetricProcLabel.Text = Localization.Obsidian.CustomMetricProcess;
        CustomMetricCurrLabel.Text = Localization.Obsidian.CustomMetricCurrent;
        CustomMetricTargetLabel.Text = Localization.Obsidian.CustomMetricTarget;
        CustomMetricModeLabel.Text = Localization.Obsidian.CustomMetricMode;

        CheckUpdateButton.Content = pendingUpdate is { UpdateAvailable: true, DownloadUrl: not null, SumsUrl: not null }
            ? Localization.Updates.UpdateNowButton(pendingUpdate.LatestVersion.TrimStart('v', 'V'))
            : Localization.Updates.CheckButton;
        AutomationProperties.SetName(ExportDiagnosticsButton, Localization.Diagnostics.ExportButton);

        RenderPtProfiles();
        RenderValProfiles();
        if (customWindows.Count == 0)
            PopulateCustomWindowCombo(applySavedSelection: false);
        ApplyLanguageV14();
    }

    void RefreshFrameHoldStatus()
    {
        var status = frameHoldSession.CurrentStatus;
        var state = status.State;
        string text = state switch
        {
            FrameHoldState.Disabled => Localization.T("Đã tắt", "Disabled"),
            FrameHoldState.Unavailable => Localization.T("Không khả dụng", "Unavailable"),
            FrameHoldState.Ready => Localization.T("Sẵn sàng", "Ready"),
            FrameHoldState.Activating => Localization.T("Đang kích hoạt", "Activating"),
            FrameHoldState.Holding => Localization.T("Đang giữ khung hình", "Holding"),
            FrameHoldState.Releasing => Localization.T("Đang khôi phục", "Releasing"),
            _ => Localization.T("Không thể kích hoạt", "Error")
        };
        bool statusChanged = FrameHoldStatus.Text != text;
        FrameHoldStatus.Text = text;
        var statusBrush = (Brush)FrameHoldCard.FindResource(state switch
        {
            FrameHoldState.Ready => "SuccessBrush",
            FrameHoldState.Holding => "WarningBrush",
            FrameHoldState.Error => "ErrorBrush",
            FrameHoldState.Activating or FrameHoldState.Releasing => "AccentBrush",
            _ => "SecondaryTextBrush"
        });
        FrameHoldStatus.Foreground = statusBrush;
        FrameHoldStatusIconBorder.BorderBrush = statusBrush;
        FrameHoldStatusIconPath.Stroke = statusBrush;
        FrameHoldStatusIconPath.Data = System.Windows.Media.Geometry.Parse(state switch
        {
            FrameHoldState.Ready => "M 2.5,6.5 L 5.2,9.2 L 10.5,3.5",
            FrameHoldState.Holding => "M 4,3 L 4,10 M 8.5,3 L 8.5,10",
            FrameHoldState.Error => "M 6,2.5 L 6,7.2 M 6,9.5 L 6,9.8",
            FrameHoldState.Activating or FrameHoldState.Releasing => "M 6,3 A 3,3 0 1 1 5.99,3",
            _ => "M 3,6.5 L 9.5,6.5"
        });
        FrameHoldStatus.ToolTip = status.ReasonCode switch
        {
            "viewport_conflict" => Localization.T("Khôi phục khung rộng hoặc chế độ màn hình trước.", "Restore wide view or display mode first."),
            "target_minimized" => Localization.T("Khôi phục cửa sổ Play Together.", "Restore the Play Together window."),
            "target_not_foreground" => Localization.T("Đưa cửa sổ Play Together lên trước.", "Bring the Play Together window to the foreground."),
            "multiple_targets" => Localization.T("Chỉ mở một cửa sổ Play Together.", "Keep only one Play Together window open."),
            "rbutton_held" => Localization.T("Thả nút chuột phải.", "Release the right mouse button."),
            "hotkey_unavailable" => Localization.T("Phím tắt giữ khung hình chưa sẵn sàng.", "The Frame Hold hotkey is unavailable."),
            _ when state == FrameHoldState.Unavailable => Localization.T(
                "Mở Play Together trên Steam ở chế độ cửa sổ có thanh tiêu đề.", "Open Play Together on Steam in windowed mode with a title bar."),
            _ => null
        };
        FrameHoldResumeHint.Visibility = state == FrameHoldState.Holding ? Visibility.Visible : Visibility.Collapsed;
        if (statusChanged && UIElementAutomationPeer.FromElement(FrameHoldStatus) is { } peer)
            peer.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);
    }

    // --- Custom Profiles (Play Together & Valorant) ---

    void PtSaveProfileClick(object sender, RoutedEventArgs e)
    {
        if (ptProfiles.Count >= ViewportSession.MaxCustomProfiles)
        {
            viewportError = Localization.Profiles.LimitReached;
            Refresh();
            return;
        }
        PtProfileInputRow.Visibility = Visibility.Visible;
        PtProfileNameInput.Text = "";
        PtProfileNameInput.Focus();
    }

    void PtProfileCancelClick(object sender, RoutedEventArgs e)
    {
        PtProfileInputRow.Visibility = Visibility.Collapsed;
        PtProfileNameInput.Text = "";
    }

    void PtProfileConfirmClick(object sender, RoutedEventArgs e) => CommitPtProfile();

    void PtProfileNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CommitPtProfile();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            PtProfileCancelClick(sender, e);
        }
    }

    void CommitPtProfile()
    {
        string name = PtProfileNameInput.Text.Trim();
        if (string.IsNullOrEmpty(name) || !TryReadTargetSize(out int w, out int h, out _))
        {
            viewportError = Localization.Profiles.InvalidInput;
            Refresh();
            return;
        }
        if (ptProfiles.Count >= ViewportSession.MaxCustomProfiles)
        {
            viewportError = Localization.Profiles.LimitReached;
            PtProfileInputRow.Visibility = Visibility.Collapsed;
            Refresh();
            return;
        }
        ptProfiles.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        ptProfiles.Add(new ViewportSession.PtProfile(name, w, h));
        PtProfileInputRow.Visibility = Visibility.Collapsed;
        PtProfileNameInput.Text = "";
        viewportError = null;
        SaveCurrentSettings();
        RenderPtProfiles();
        RebuildTrayProfilesMenu();
        Refresh();
        ShowToast(Localization.T("Đã lưu preset", "Preset saved"));
    }

    void RenderPtProfiles()
    {
        PtProfilesPanel.Children.Clear();
        for (int i = 0; i < ptProfiles.Count; i++)
        {
            var profile = ptProfiles[i];
            int index = i;
            PtProfilesPanel.Children.Add(BuildProfileChip(
                $"{profile.Name} · {profile.Width}×{profile.Height}",
                $"PtProfileChip_{i}",
                $"PtProfileDelete_{i}",
                () => ApplyPtProfile(profile),
                () =>
                {
                    if (index < ptProfiles.Count) ptProfiles.RemoveAt(index);
                    SaveCurrentSettings();
                    RenderPtProfiles();
                    RebuildTrayProfilesMenu();
                    ShowToast(Localization.T("Đã xóa preset", "Preset deleted"));
                }));
        }
        PtSaveProfileButton.IsEnabled = ptProfiles.Count < ViewportSession.MaxCustomProfiles;
        PtSaveProfileButton.ToolTip = ptProfiles.Count >= ViewportSession.MaxCustomProfiles
            ? Localization.Profiles.LimitReached
            : Localization.Profiles.SaveButton;
    }

    void ApplyPtProfile(ViewportSession.PtProfile profile)
    {
        if (viewportBusy || viewportChild != null) return;
        initializing = true;
        WidthInput.Text = profile.Width.ToString();
        HeightInput.Text = profile.Height.ToString();
        initializing = false;
        viewportError = null;
        UpdateSizePreview();
        SaveCurrentSettings();
        Refresh();
    }

    void ValSaveProfileClick(object sender, RoutedEventArgs e)
    {
        if (valProfiles.Count >= ViewportSession.MaxCustomProfiles)
        {
            displayError = Localization.Profiles.LimitReached;
            Refresh();
            return;
        }
        ValProfileInputRow.Visibility = Visibility.Visible;
        ValProfileNameInput.Text = "";
        ValProfileNameInput.Focus();
    }

    void ValProfileCancelClick(object sender, RoutedEventArgs e)
    {
        ValProfileInputRow.Visibility = Visibility.Collapsed;
        ValProfileNameInput.Text = "";
    }

    void ValProfileConfirmClick(object sender, RoutedEventArgs e) => CommitValProfile();

    void ValProfileNameKeyDown(object sender, KeyEventArgs e)
    {
        if (e.Key == Key.Enter)
        {
            e.Handled = true;
            CommitValProfile();
        }
        else if (e.Key == Key.Escape)
        {
            e.Handled = true;
            ValProfileCancelClick(sender, e);
        }
    }

    void CommitValProfile()
    {
        string name = ValProfileNameInput.Text.Trim();
        if (string.IsNullOrEmpty(name) || ValResCombo.SelectedItem is not ResComboItem res || ValHzCombo.SelectedItem is not HzComboItem hz)
        {
            displayError = Localization.Profiles.InvalidInput;
            Refresh();
            return;
        }
        if (valProfiles.Count >= ViewportSession.MaxCustomProfiles)
        {
            displayError = Localization.Profiles.LimitReached;
            ValProfileInputRow.Visibility = Visibility.Collapsed;
            Refresh();
            return;
        }
        valProfiles.RemoveAll(p => string.Equals(p.Name, name, StringComparison.OrdinalIgnoreCase));
        valProfiles.Add(new ViewportSession.ValProfile(name, res.Option.Width, res.Option.Height, hz.Hz));
        ValProfileInputRow.Visibility = Visibility.Collapsed;
        ValProfileNameInput.Text = "";
        displayError = null;
        SaveCurrentSettings();
        RenderValProfiles();
        RebuildTrayProfilesMenu();
        Refresh();
        ShowToast(Localization.T("Đã lưu preset", "Preset saved"));
    }

    void RenderValProfiles()
    {
        ValProfilesPanel.Children.Clear();
        for (int i = 0; i < valProfiles.Count; i++)
        {
            var profile = valProfiles[i];
            int index = i;
            ValProfilesPanel.Children.Add(BuildProfileChip(
                $"{profile.Name} · {profile.Width}×{profile.Height}@{profile.Hz}",
                $"ValProfileChip_{i}",
                $"ValProfileDelete_{i}",
                () => ApplyValProfile(profile),
                () =>
                {
                    if (index < valProfiles.Count) valProfiles.RemoveAt(index);
                    SaveCurrentSettings();
                    RenderValProfiles();
                    RebuildTrayProfilesMenu();
                    ShowToast(Localization.T("Đã xóa preset", "Preset deleted"));
                }));
        }
        ValSaveProfileButton.IsEnabled = valProfiles.Count < ViewportSession.MaxCustomProfiles;
        ValSaveProfileButton.ToolTip = valProfiles.Count >= ViewportSession.MaxCustomProfiles
            ? Localization.Profiles.LimitReached
            : Localization.Profiles.SaveButton;
    }

    void ApplyValProfile(ViewportSession.ValProfile profile)
    {
        if (displayBusy || displayChild != null) return;
        if (ValMonitorCombo.SelectedItem is MonitorComboItem mon)
        {
            var resItems = ValResCombo.ItemsSource as IEnumerable<ResComboItem>;
            var matchRes = resItems?.FirstOrDefault(r => r.Option.Width == profile.Width && r.Option.Height == profile.Height);
            if (matchRes != null)
            {
                updatingCombos = true;
                ValResCombo.SelectedItem = matchRes;
                PopulateHzCombo(matchRes.Option, profile.Hz);
                updatingCombos = false;
            }
            else
            {
                savedValWidth = profile.Width;
                savedValHeight = profile.Height;
                savedValHz = profile.Hz;
                PopulateMonitorModes(mon.Monitor, applySavedSelection: true, prevRes: null, prevHz: null);
            }
        }
        displayError = null;
        SaveCurrentSettings(profile.Width, profile.Height, profile.Hz);
        Refresh();
    }

    Border BuildProfileChip(string label, string applyId, string deleteId, Action onApply, Action onDelete)
    {
        var applyBtn = new Button
        {
            Style = (Style)FindResource("SecondaryOutlineButton"),
            MinHeight = 24,
            Padding = new Thickness(8, 2, 6, 2),
            FontSize = 11.5,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Content = label
        };
        AutomationProperties.SetAutomationId(applyBtn, applyId);
        applyBtn.Click += (_, _) => onApply();

        var delBtn = new Button
        {
            Style = (Style)FindResource("SecondaryOutlineButton"),
            MinHeight = 24,
            Padding = new Thickness(5, 2, 7, 2),
            FontSize = 11,
            BorderThickness = new Thickness(0),
            Background = Brushes.Transparent,
            Foreground = PresetSubMuted,
            Content = "×",
            ToolTip = Localization.Profiles.DeleteTooltip
        };
        AutomationProperties.SetAutomationId(delBtn, deleteId);
        AutomationProperties.SetName(delBtn, $"{Localization.Profiles.DeleteTooltip} {label}");
        delBtn.Click += (_, _) => onDelete();

        var row = new StackPanel { Orientation = Orientation.Horizontal };
        row.Children.Add(applyBtn);
        row.Children.Add(delBtn);

        return new Border
        {
            Background = PresetBg,
            BorderBrush = PresetBorder,
            BorderThickness = new Thickness(1),
            CornerRadius = new CornerRadius(6),
            Margin = new Thickness(0, 2, 6, 2),
            Child = row
        };
    }

    void RebuildTrayProfilesMenu()
    {
        trayProfilesItem.DropDownItems.Clear();
        if (ptProfiles.Count == 0 && valProfiles.Count == 0)
        {
            trayProfilesItem.DropDownItems.Add(new Forms.ToolStripMenuItem(Localization.Profiles.TrayEmpty) { Enabled = false });
            return;
        }
        foreach (var p in ptProfiles)
        {
            var profile = p;
            trayProfilesItem.DropDownItems.Add(new Forms.ToolStripMenuItem(
                $"PT · {profile.Name} ({profile.Width}×{profile.Height})",
                null,
                (_, _) => Dispatcher.BeginInvoke(() =>
                {
                    ModeTabs.SelectedIndex = 0;
                    ApplyPtProfile(profile);
                })));
        }
        if (ptProfiles.Count > 0 && valProfiles.Count > 0)
            trayProfilesItem.DropDownItems.Add(new Forms.ToolStripSeparator());
        foreach (var p in valProfiles)
        {
            var profile = p;
            trayProfilesItem.DropDownItems.Add(new Forms.ToolStripMenuItem(
                $"VAL · {profile.Name} ({profile.Width}×{profile.Height}@{profile.Hz})",
                null,
                (_, _) => Dispatcher.BeginInvoke(() =>
                {
                    ModeTabs.SelectedIndex = 1;
                    ApplyValProfile(profile);
                })));
        }
    }

    // --- GPU Scaling Assistant ---

    void OpenGpuPanelClick(object sender, RoutedEventArgs e)
    {
        if (GpuDiagnostics.TryOpenGpuControlPanel(gpuInfo.Vendor))
        {
            ValGpuStatusText.Visibility = Visibility.Collapsed;
            return;
        }
        ValGpuStatusText.Text = Localization.GpuScaling.OpenFailed;
        ValGpuStatusText.Visibility = Visibility.Visible;
    }

    // --- Tab 3: Custom Game ---

    void ScanWindowsClick(object sender, RoutedEventArgs e)
    {
        customError = null;
        ScanCustomWindows(applySavedSelection: false);
        Refresh();
        ShowToast(Localization.T("Đã quét cửa sổ", "Window scan complete"));
    }

    void ScanCustomWindows(bool applySavedSelection)
    {
        customWindows = CustomWindowScanner.ListCandidateWindows();
        PopulateCustomWindowCombo(applySavedSelection);
    }

    void PopulateCustomWindowCombo(bool applySavedSelection)
    {
        var prev = CustomWindowCombo.SelectedItem as CustomWindowComboItem;
        updatingCombos = true;
        CustomWindowHeader.Text = customWindows.Count > 0
            ? Localization.T($"CỬA SỔ ĐANG CHẠY ({customWindows.Count})", $"RUNNING WINDOWS ({customWindows.Count})")
            : Localization.CustomGame.WindowHeader;
        if (customWindows.Count == 0)
        {
            CustomWindowCombo.ItemsSource = Array.Empty<CustomWindowComboItem>();
            CustomWindowCombo.SelectedItem = null;
            CustomAdminWarningBanner.Visibility = Visibility.Collapsed;
            updatingCombos = false;
            return;
        }

        var items = customWindows.Select(w =>
        {
            string title = string.IsNullOrWhiteSpace(w.Title) ? w.ProcessName : w.Title.Trim();
            string shortTitle = title.Length > 42 ? title[..42] + "…" : title;
            string sub = $"{w.ProcessName}.exe · {w.Width} × {w.Height}";
            ProcessIconCache.TryGetValue(w.ProcessName, out var cachedIcon);
            return new CustomWindowComboItem(w, $"{shortTitle} — {sub}", shortTitle, sub, cachedIcon);
        }).ToList();

        CustomWindowComboItem? selected = null;
        if (!applySavedSelection && prev != null)
            selected = items.FirstOrDefault(i => i.Window.Hwnd == prev.Window.Hwnd)
                ?? items.FirstOrDefault(i => string.Equals(i.Window.ProcessName, prev.Window.ProcessName, StringComparison.OrdinalIgnoreCase));
        if (selected == null && !string.IsNullOrWhiteSpace(savedCustomProcessName))
            selected = items.FirstOrDefault(i => string.Equals(i.Window.ProcessName, savedCustomProcessName, StringComparison.OrdinalIgnoreCase));
        selected ??= items[0];

        CustomWindowCombo.ItemsSource = items;
        CustomWindowCombo.SelectedItem = selected;
        CustomAdminWarningBanner.Visibility = selected.Window.IsElevated ? Visibility.Visible : Visibility.Collapsed;
        updatingCombos = false;

        LoadMissingWindowIconsAsync(customWindows);
    }

    void LoadMissingWindowIconsAsync(IReadOnlyList<CandidateWindow> windows)
    {
        var missing = windows
            .Where(w => !ProcessIconCache.ContainsKey(w.ProcessName))
            .GroupBy(w => w.ProcessName, StringComparer.OrdinalIgnoreCase)
            .Select(g => (g.First().ProcessName, g.First().ProcessId))
            .ToArray();
        if (missing.Length == 0) return;

        _ = Task.Run(() =>
        {
            bool anyLoaded = false;
            foreach (var (procName, pid) in missing)
            {
                ImageSource? icon = TryExtractProcessIcon(pid);
                lock (ProcessIconCache)
                {
                    ProcessIconCache[procName] = icon;
                }
                if (icon != null) anyLoaded = true;
            }
            if (anyLoaded)
            {
                Dispatcher.BeginInvoke(() =>
                {
                    if (!initializing && customWindows.Count > 0)
                        PopulateCustomWindowCombo(applySavedSelection: false);
                });
            }
        });
    }

    static ImageSource? TryExtractProcessIcon(int pid)
    {
        try
        {
            using var proc = Process.GetProcessById(pid);
            string? path = proc.MainModule?.FileName;
            if (string.IsNullOrWhiteSpace(path) || !System.IO.File.Exists(path)) return null;
            using var ico = System.Drawing.Icon.ExtractAssociatedIcon(path);
            if (ico == null) return null;
            var src = System.Windows.Interop.Imaging.CreateBitmapSourceFromHIcon(
                ico.Handle, Int32Rect.Empty, System.Windows.Media.Imaging.BitmapSizeOptions.FromWidthAndHeight(24, 24));
            src.Freeze();
            return src;
        }
        catch
        {
            return null;
        }
    }

    void CustomWindowChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos) return;
        if (CustomWindowCombo.SelectedItem is CustomWindowComboItem item)
        {
            savedCustomProcessName = item.Window.ProcessName;
            CustomAdminWarningBanner.Visibility = item.Window.IsElevated ? Visibility.Visible : Visibility.Collapsed;
            SaveCurrentSettings();
        }
        else
        {
            CustomAdminWarningBanner.Visibility = Visibility.Collapsed;
        }
        customError = null;
        Refresh();
    }

    void CustomModeBorderlessClick(object sender, RoutedEventArgs e)
    {
        if (viewportChild != null || displayChild != null || viewportBusy || displayBusy) return;
        customDisplayMode = false;
        customError = null;
        UpdateCustomModeButtons();
        SaveCurrentSettings();
        Refresh();
    }

    void CustomModeDisplayClick(object sender, RoutedEventArgs e)
    {
        if (viewportChild != null || displayChild != null || viewportBusy || displayBusy) return;
        customDisplayMode = true;
        customError = null;
        UpdateCustomModeButtons();
        SaveCurrentSettings();
        Refresh();
    }

    void UpdateCustomModeButtons()
    {
        CustomModeBorderlessButton.Background = !customDisplayMode ? SegActiveBg : Brushes.Transparent;
        CustomModeBorderlessButton.BorderBrush = !customDisplayMode ? SegActiveBorder : Brushes.Transparent;
        CustomModeBorderlessButton.Foreground = !customDisplayMode ? SegActiveText : SegInactiveText;
        CustomModeDisplayButton.Background = customDisplayMode ? SegActiveBg : Brushes.Transparent;
        CustomModeDisplayButton.BorderBrush = customDisplayMode ? SegActiveBorder : Brushes.Transparent;
        CustomModeDisplayButton.Foreground = customDisplayMode ? SegActiveText : SegInactiveText;
        CustomBorderlessPanel.Visibility = customDisplayMode ? Visibility.Collapsed : Visibility.Visible;
        CustomDisplayPanel.Visibility = customDisplayMode ? Visibility.Visible : Visibility.Collapsed;
    }

    void CustomSizeInputChanged(object sender, TextChangedEventArgs e)
    {
        if (initializing) return;
        customError = null;
        Refresh();
    }

    void CustomAutoRestoreChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        if (CustomAutoRestoreOnExit.IsChecked != true) ResetCustomProcessWatch();
        SaveCurrentSettings();
    }

    void CustomApplyClick(object sender, RoutedEventArgs e)
    {
        if (customDisplayMode) _ = ApplyDisplayMode(ActiveSessionOwner.CustomDisplay);
        else _ = ChangeViewport(restoreOnly: false, forCustomGame: true);
    }

    void CustomRestoreClick(object sender, RoutedEventArgs e) => HandleRestoreAll();

    bool TryReadCustomSize(out int width, out int height, out string? validationError)
    {
        height = 0;
        if (!int.TryParse(CustomWidthInput.Text.Trim(), out width) || !int.TryParse(CustomHeightInput.Text.Trim(), out height))
        {
            validationError = Localization.T(
                "Hãy nhập chiều rộng và chiều cao là số nguyên hợp lệ.",
                "Enter valid integer width and height values.");
            return false;
        }
        validationError = ViewportSession.ValidateSize(width, height);
        return validationError == null;
    }

    void PopulateCustomDisplayCombos(bool applySavedSelection)
    {
        if (lastScan is not { Ok: true, Monitors.Length: > 0 })
        {
            CustomMonitorInfo.Text = Localization.T("Không đọc được thông tin màn hình", "Unable to read display info");
            CustomMonitorCombo.Visibility = Visibility.Collapsed;
            updatingCombos = true;
            CustomMonitorCombo.ItemsSource = Array.Empty<MonitorComboItem>();
            CustomResCombo.ItemsSource = Array.Empty<ResComboItem>();
            CustomHzCombo.ItemsSource = Array.Empty<HzComboItem>();
            updatingCombos = false;
            return;
        }

        var prevMon = CustomMonitorCombo.SelectedItem as MonitorComboItem;
        var prevRes = CustomResCombo.SelectedItem as ResComboItem;
        var prevHz = CustomHzCombo.SelectedItem as HzComboItem;
        var monitorItems = lastScan.Monitors.Select(BuildMonitorComboItem).ToList();
        var selectedMon = (!applySavedSelection && prevMon != null
            ? monitorItems.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, prevMon.Monitor.DeviceName, StringComparison.OrdinalIgnoreCase))
            : null) ?? monitorItems.FirstOrDefault(i => i.Monitor.IsPrimary) ?? monitorItems[0];

        updatingCombos = true;
        CustomMonitorCombo.Visibility = monitorItems.Count >= 2 ? Visibility.Visible : Visibility.Collapsed;
        CustomMonitorCombo.ItemsSource = monitorItems;
        CustomMonitorCombo.SelectedItem = selectedMon;
        PopulateCustomMonitorModes(selectedMon.Monitor, prevRes, prevHz);
        updatingCombos = false;
    }

    void RebuildCustomDisplayComboLabels() => PopulateCustomDisplayCombos(applySavedSelection: false);

    void PopulateCustomMonitorModes(DisplayModeSession.DisplayMonitorInfo monitor, ResComboItem? prevRes, HzComboItem? prevHz)
    {
        string monName = string.IsNullOrWhiteSpace(monitor.FriendlyName) ? monitor.DeviceName : monitor.FriendlyName;
        CustomMonitorInfo.Text = $"{monName} · {monitor.CurrentWidth}×{monitor.CurrentHeight} @ {monitor.CurrentHz} Hz";

        var ordered = monitor.Modes
            .OrderBy(o => o.Width == monitor.CurrentWidth && o.Height == monitor.CurrentHeight ? 2 : o.AspectLabel is "4:3" or "5:4" ? 0 : 1)
            .ThenByDescending(o => o.Width)
            .ThenByDescending(o => o.Height)
            .Select(o => new ResComboItem(o, $"{o.Width}×{o.Height} · {o.AspectLabel}"))
            .ToList();

        var selectedRes = (prevRes != null
            ? ordered.FirstOrDefault(i => i.Option.Width == prevRes.Option.Width && i.Option.Height == prevRes.Option.Height)
            : null) ?? ordered.FirstOrDefault(i => i.Option.Recommended) ?? ordered.FirstOrDefault();

        CustomResCombo.ItemsSource = ordered;
        CustomResCombo.SelectedItem = selectedRes;
        PopulateCustomHzCombo(selectedRes?.Option, prevHz?.Hz);
    }

    void PopulateCustomHzCombo(DisplayModeSession.ResolutionOption? option, int? preferredHz)
    {
        if (option == null || option.RefreshRatesHz.Length == 0)
        {
            CustomHzCombo.ItemsSource = Array.Empty<HzComboItem>();
            CustomHzCombo.SelectedItem = null;
            return;
        }
        var items = option.RefreshRatesHz
            .Select((hz, idx) => new HzComboItem(hz, idx == 0 ? $"{hz} Hz (Max)" : $"{hz} Hz"))
            .ToList();
        CustomHzCombo.ItemsSource = items;
        CustomHzCombo.SelectedItem = (preferredHz.HasValue ? items.FirstOrDefault(i => i.Hz == preferredHz.Value) : null) ?? items[0];
    }

    void CustomMonitorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos || CustomMonitorCombo.SelectedItem is not MonitorComboItem item) return;
        updatingCombos = true;
        PopulateCustomMonitorModes(item.Monitor, null, null);
        updatingCombos = false;
        customError = null;
        Refresh();
    }

    void CustomResChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos) return;
        updatingCombos = true;
        PopulateCustomHzCombo((CustomResCombo.SelectedItem as ResComboItem)?.Option, null);
        updatingCombos = false;
        customError = null;
        Refresh();
    }

    void CustomHzChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos) return;
        customError = null;
        Refresh();
    }

    void ResetCustomProcessWatch()
    {
        customProcessSeenRunning = false;
        customProcessExitedTicks = 0;
    }

    static bool IsProcessRunning(string processName)
    {
        var processes = Process.GetProcessesByName(processName);
        try { return processes.Length > 0; }
        finally
        {
            foreach (var p in processes) p.Dispose();
        }
    }

    void RefreshCustomGame()
    {
        bool showConfirm = displayChild != null && !displayConfirmed && !displayConfirmDialogOpen && activeSessionOwner == ActiveSessionOwner.CustomDisplay;
        CustomConfirmBanner.Visibility = showConfirm ? Visibility.Visible : Visibility.Collapsed;
        if (showConfirm && displayConfirmDeadline != null)
        {
            int remaining = Math.Max(0, DisplayModeSession.ConfirmTimeoutSeconds - (int)displayConfirmDeadline.Elapsed.TotalSeconds);
            CustomCountdownText.Text = Localization.T(
                $"Giữ cấu hình mới? Tự hoàn tác sau {remaining}s",
                $"Keep new display mode? Reverting in {remaining}s");
        }
        CustomConfirmButton.IsEnabled = showConfirm && !displayBusy;
        CustomRevertButton.IsEnabled = showConfirm && !displayBusy;

        bool otherSessionActive = (viewportChild != null && activeSessionOwner != ActiveSessionOwner.CustomBorderless)
            || (displayChild != null && activeSessionOwner != ActiveSessionOwner.CustomDisplay);
        bool customActive = (viewportChild != null && activeSessionOwner == ActiveSessionOwner.CustomBorderless)
            || (displayChild != null && activeSessionOwner == ActiveSessionOwner.CustomDisplay);

        string state, detail;
        Brush dot = DotMuted;
        if (viewportBusy || displayBusy)
        {
            (state, detail) = (
                Localization.T("Đang xử lý…", "Working…"),
                Localization.T("Đang cập nhật trạng thái game.", "Updating game state."));
            dot = DotWarn;
        }
        else if (activeSessionOwner == ActiveSessionOwner.CustomBorderless && viewportChild != null)
        {
            (state, detail) = (
                Localization.CustomGame.StatusBorderlessActive,
                $"{activeCustomProcessName} · {appliedCustomLabel}");
            dot = DotActive;
        }
        else if (activeSessionOwner == ActiveSessionOwner.CustomDisplay && displayChild != null && !displayConfirmed)
        {
            (state, detail) = (
                Localization.T($"Chờ xác nhận ({appliedValLabel})", $"Awaiting confirmation ({appliedValLabel})"),
                Localization.T("Bấm Giữ cấu hình trong 15 giây, nếu không màn hình sẽ tự hoàn tác.", "Click Keep changes within 15 seconds, or the display will revert automatically."));
            dot = DotWarn;
        }
        else if (activeSessionOwner == ActiveSessionOwner.CustomDisplay && displayChild != null)
        {
            (state, detail) = (
                Localization.CustomGame.StatusDisplayActive,
                $"{activeCustomProcessName} · {appliedValLabel}");
            dot = DotActive;
        }
        else if (otherSessionActive)
        {
            (state, detail) = (
                Localization.T("Phiên khác đang bật", "Another session is active"),
                Localization.T("Hãy khôi phục phiên đang chạy trước khi áp dụng cho game khác.", "Restore the active session before applying to another game."));
            dot = DotWarn;
        }
        else if (customNotice != null)
        {
            (state, detail) = (
                customNoticeTitle ?? Localization.T("Đã tự hoàn tác về màn hình gốc", "Reverted to original display"),
                Localization.TranslateKnownMessage(customNotice) ?? customNotice);
            dot = customNoticeTitle != null ? DotReady : DotWarn;
        }
        else if (customWindows.Count == 0)
        {
            (state, detail) = (
                Localization.CustomGame.NoWindowsFound,
                Localization.CustomGame.StatusSelectWindow);
            dot = DotMuted;
        }
        else if (CustomWindowCombo.SelectedItem is not CustomWindowComboItem sel)
        {
            (state, detail) = (
                Localization.CustomGame.StatusSelectWindow,
                Localization.CustomGame.ModeBorderlessHint);
            dot = DotMuted;
        }
        else
        {
            (state, detail) = (
                Localization.CustomGame.StatusReady,
                $"{sel.Window.ProcessName} ({sel.Window.Width}×{sel.Window.Height})");
            dot = DotReady;
        }

        if (customError != null)
        {
            (state, detail) = (
                Localization.CustomGame.StatusError,
                Localization.TranslateKnownMessage(customError) ?? customError);
            dot = DotError;
        }

        bool changed = CustomStateText.Text != state || CustomDetailText.Text != detail;
        CustomStateText.Text = state;
        CustomDetailText.Text = detail;
        CustomDetailText.ToolTip = detail;
        CustomStatusDot.Fill = dot;
        if (changed) UIElementAutomationPeer.CreatePeerForElement(CustomDetailText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

        bool canEdit = !viewportBusy && !displayBusy && viewportChild == null && displayChild == null;
        ScanWindowsButton.IsEnabled = canEdit;
        CustomWindowCombo.IsEnabled = canEdit && customWindows.Count > 0;
        CustomModeBorderlessButton.IsEnabled = canEdit;
        CustomModeDisplayButton.IsEnabled = canEdit;
        CustomWidthInput.IsEnabled = canEdit;
        CustomHeightInput.IsEnabled = canEdit;
        CustomMonitorCombo.IsEnabled = canEdit && CustomMonitorCombo.Items.Count >= 2;
        CustomResCombo.IsEnabled = canEdit && CustomResCombo.Items.Count > 0;
        CustomHzCombo.IsEnabled = canEdit && CustomHzCombo.Items.Count > 0;

        bool hasTarget = CustomWindowCombo.SelectedItem is CustomWindowComboItem;
        bool modeReady = customDisplayMode
            ? lastScan is { Ok: true } && CustomResCombo.SelectedItem != null && CustomHzCombo.SelectedItem != null
            : TryReadCustomSize(out _, out _, out _);
        CustomApplyButton.IsEnabled = canEdit && canRestore && hasTarget && modeReady;
        CustomRestoreButton.IsEnabled = !viewportBusy && !displayBusy && customActive;

        if (CustomWindowCombo.SelectedItem is CustomWindowComboItem selectedWin)
        {
            CustomEmptyState.Visibility = Visibility.Collapsed;
            CustomActivePreview.Visibility = Visibility.Visible;
            CustomPreviewProcText.Text = selectedWin.Window.ProcessName;
            CustomMetricProcVal.Text = selectedWin.Window.ProcessName;
            CustomMetricCurrVal.Text = $"{selectedWin.Window.Width} × {selectedWin.Window.Height}";
            CustomMetricModeVal.Text = customDisplayMode
                ? Localization.Obsidian.CustomModeDisplayShort
                : Localization.Obsidian.MetricModeBorderless;

            if (customDisplayMode && CustomResCombo.SelectedItem is ResComboItem cRes && CustomHzCombo.SelectedItem is HzComboItem cHz)
            {
                string targetStr = $"{cRes.Option.Width}×{cRes.Option.Height} @ {cHz.Hz}Hz";
                CustomPreviewTargetText.Text = targetStr;
                CustomMetricTargetVal.Text = targetStr;
                CustomPreviewBand.Width = 221;
                CustomPreviewBand.Height = 119;
            }
            else if (!customDisplayMode && TryReadCustomSize(out int cw, out int ch, out _))
            {
                string targetStr = $"{cw} × {ch}";
                CustomPreviewTargetText.Text = targetStr;
                CustomMetricTargetVal.Text = targetStr;
                double ratio = (double)cw / Math.Max(1, ch);
                if (ratio >= 176.0 / 86.0)
                {
                    CustomPreviewBand.Width = 176;
                    CustomPreviewBand.Height = Math.Max(18, 176.0 / ratio);
                }
                else
                {
                    CustomPreviewBand.Height = 86;
                    CustomPreviewBand.Width = Math.Max(36, 86.0 * ratio);
                }
            }
            else
            {
                CustomPreviewTargetText.Text = "--";
                CustomMetricTargetVal.Text = "--";
            }
        }
        else
        {
            CustomEmptyState.Visibility = Visibility.Visible;
            CustomActivePreview.Visibility = Visibility.Collapsed;
        }
    }

    // --- Updates & Diagnostics ---

    void CheckUpdateClick(object sender, RoutedEventArgs e)
    {
        if (updateInProgress) return;
        if (pendingUpdate is { UpdateAvailable: true, DownloadUrl: not null, SumsUrl: not null })
            _ = InstallPendingUpdateAsync(pendingUpdate);
        else
            _ = CheckForUpdatesAsync(fromTray: false);
    }

    async Task CheckForUpdatesAsync(bool fromTray)
    {
        if (updateInProgress) return;
        CheckUpdateButton.IsEnabled = false;
        pendingReleaseUrl = null;
        pendingUpdate = null;
        CheckUpdateButton.Content = Localization.Updates.CheckButton;
        ShowUtilityStatus(Localization.Updates.Checking, isLink: false);
        var result = await UpdateService.CheckForUpdatesAsync(AppLogger.AppVersion);
        CheckUpdateButton.IsEnabled = true;
        ShowToast(result.Success ? Localization.T("Đã kiểm tra cập nhật", "Update check complete") : Localization.T("Không thể kiểm tra cập nhật", "Update check failed"));

        if (!result.Success)
        {
            ShowUtilityStatus(Localization.Updates.ConnectionError, isLink: false);
            return;
        }
        if (result.UpdateAvailable)
        {
            pendingReleaseUrl = result.ReleaseUrl;
            pendingUpdate = result;
            ViewChangelogButton.Tag = result.ReleaseUrl;
            string ver = result.LatestVersion.TrimStart('v', 'V');
            bool canAutoInstall = !string.IsNullOrWhiteSpace(result.DownloadUrl) && !string.IsNullOrWhiteSpace(result.SumsUrl);
            string msg = canAutoInstall ? Localization.Updates.AvailableAuto(ver) : Localization.Updates.Available(ver);
            if (canAutoInstall)
            {
                CheckUpdateButton.Content = Localization.Updates.UpdateNowButton(ver);
                CheckUpdateButton.Background = Brush("#14332E");
                CheckUpdateButton.BorderBrush = Brush("#5EEAD4");
            }
            ShowUtilityStatus(msg, isLink: true);
            if (fromTray && !IsVisible)
                trayIcon.ShowBalloonTip(4000, "PT ViewScale", msg, Forms.ToolTipIcon.Info);
        }
        else
        {
            CheckUpdateButton.Background = Brush("#1F2D3D");
            CheckUpdateButton.BorderBrush = Brush("#7594B7");
            ShowUtilityStatus(Localization.Updates.UpToDate(result.CurrentVersion), isLink: false);
        }
    }

    async Task InstallPendingUpdateAsync(UpdateCheckResult update)
    {
        updateInProgress = true;
        CheckUpdateButton.IsEnabled = false;
        CheckUpdateButton.Content = Localization.Updates.UpdatingButton;
        ShowUtilityStatus(Localization.Updates.FetchingSums, isLink: false);

        try
        {
            var progress = new Progress<UpdateDownloadProgress>(p =>
            {
                double rxMb = p.BytesReceived / (1024.0 * 1024.0);
                if (p.TotalBytes is > 0)
                {
                    double totalMb = p.TotalBytes.Value / (1024.0 * 1024.0);
                    int pct = (int)Math.Clamp(p.BytesReceived * 100L / p.TotalBytes.Value, 0, 100);
                    ShowUtilityStatus(Localization.Updates.Downloading(pct, rxMb, totalMb), isLink: false);
                }
                else
                {
                    ShowUtilityStatus(Localization.Updates.DownloadingUnknown(rxMb), isLink: false);
                }
            });

            string stagedExe = await UpdateService.DownloadAndStageUpdateAsync(
                update,
                progress,
                stage => Dispatcher.BeginInvoke(() =>
                {
                    string text = stage switch
                    {
                        "sums" => Localization.Updates.FetchingSums,
                        "verify" => Localization.Updates.Verifying,
                        "extract" => Localization.Updates.Extracting,
                        _ => UtilityStatusText.Text
                    };
                    ShowUtilityStatus(text, isLink: false);
                }));

            ShowUtilityStatus(Localization.Updates.Installing, isLink: false);
            if (!UpdateService.LaunchUpdateInstaller(stagedExe))
            {
                ShowUtilityStatus(Localization.Updates.Cancelled, isLink: false);
                ShowToast(Localization.Updates.Cancelled);
                return;
            }

            // Cleanly restore active sessions, release single-instance mutex, and exit so helper overwrites & relaunches.
            forceExit = true;
            Close();
        }
        catch (Exception ex)
        {
            AppLogger.Error("Auto-update failed", ex);
            ShowUtilityStatus(Localization.Updates.Failed(ex.Message), isLink: true);
            ShowToast(Localization.T("Cập nhật thất bại", "Update failed"));
        }
        finally
        {
            updateInProgress = false;
            CheckUpdateButton.IsEnabled = true;
            CheckUpdateButton.Content = pendingUpdate is { UpdateAvailable: true, DownloadUrl: not null, SumsUrl: not null }
                ? Localization.Updates.UpdateNowButton(pendingUpdate.LatestVersion.TrimStart('v', 'V'))
                : Localization.Updates.CheckButton;
        }
    }

    void ExportDiagnosticsClick(object sender, RoutedEventArgs e) => ExportDiagnostics();

    void ExportDiagnostics()
    {
        try
        {
            string path = GpuDiagnostics.ExportDiagnosticReport(AppLogger.AppVersion, lastScan?.Monitors);
            DiagnosticStatusText.Text = Localization.Diagnostics.ExportedAt(path);
            ShowToast(Localization.T("Đã xuất báo cáo chẩn đoán", "Diagnostic report exported"));
            if (Environment.GetEnvironmentVariable("PTVIEWSCALE_NO_EXPLORER") != "1")
            {
                try { Process.Start(new ProcessStartInfo("explorer.exe", $"/select,\"{path}\"") { UseShellExecute = true }); }
                catch { }
            }
        }
        catch (Exception ex)
        {
            DiagnosticStatusText.Text = Localization.Diagnostics.ExportFailed(ex.Message);
            ShowToast(Localization.T("Không thể xuất báo cáo", "Diagnostic export failed"));
        }
    }

    void UtilityStatusClick(object sender, RoutedEventArgs e)
    {
        if (string.IsNullOrWhiteSpace(pendingReleaseUrl)) return;
        try { Process.Start(new ProcessStartInfo(pendingReleaseUrl) { UseShellExecute = true }); }
        catch { }
    }

    void ShowUtilityStatus(string text, bool isLink)
    {
        UtilityStatusText.Text = text;
        UtilityStatusText.Foreground = isLink ? PresetSelectedBorder : PresetSubMuted;
        UtilityStatusText.TextDecorations = isLink ? TextDecorations.Underline : null;
        UtilityStatusButton.Cursor = isLink ? Cursors.Hand : Cursors.Arrow;
        UtilityStatusButton.Visibility = Visibility.Visible;
    }
}
