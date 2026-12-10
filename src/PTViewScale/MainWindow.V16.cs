using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Media;
using PTViewScale.Backdrop;
using PTViewScale.FocusMode;
using PTViewScale.MiniMode;
using PTViewScale.QuickCommand;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow
{
    const int QuickCommandHotkey = 5;

    static readonly Brush BackdropActiveBg = Brush("#142A27");
    static readonly Brush BackdropActiveBorder = Brush("#2A6B5E");
    static readonly Brush BackdropActiveFg = Brush("#65D4BC");
    static readonly Brush BackdropIdleBg = Brush("#121821");
    static readonly Brush BackdropIdleBorder = Brush("#2A3442");
    static readonly Brush BackdropIdleFg = Brush("#949CAD");

    [DllImport("user32.dll", EntryPoint = "GetForegroundWindow")]
    static extern nint GetForegroundWindowV16();

    AmbientBackdropService? backdropService;
    HotkeyBinding quickCommandBinding = HotkeyBinding.DefaultQuickCommand;
    bool canQuickCommandHotkey;
    bool backdropEnabled;
    double backdropOpacity = 0.80;
    bool backdropClickThrough = true;
    bool updatingBackdropUi;
    Forms.ToolStripMenuItem? trayQuickCommandItem;

    void InitializeV16(ViewportSession.SavedSettings saved)
    {
        quickCommandBinding = HotkeyBinding.NormalizeQuickCommand(
            saved.QuickCommandHotkey, toggleBinding, restoreBinding, frameHoldBinding, miniModeBinding, focusModeBinding);

        backdropEnabled = saved.BackdropEnabled;
        backdropOpacity = AmbientBackdropOptions.ClampOpacity(saved.BackdropOpacity <= 0 ? 0.80 : saved.BackdropOpacity);
        backdropClickThrough = saved.BackdropClickThrough;

        backdropService = new AmbientBackdropService(Dispatcher);
        backdropService.StateChanged += _ => Dispatcher.BeginInvoke(RefreshBackdropUi);

        updatingBackdropUi = true;
        BackdropEnabledToggle.IsChecked = backdropEnabled;
        BackdropOpacitySlider.Value = Math.Clamp(Math.Round(backdropOpacity * 100.0), 10, 95);
        BackdropOpacityValueText.Text = $"{(int)Math.Round(backdropOpacity * 100.0)}%";
        BackdropClickThroughCheck.IsChecked = backdropClickThrough;
        updatingBackdropUi = false;

        trayQuickCommandItem = new Forms.ToolStripMenuItem("Quick Command", null, (_, _) => Dispatcher.BeginInvoke(OpenQuickCommandPalette));
        int insertIndex = trayInspectorItem != null ? trayMenu.Items.IndexOf(trayInspectorItem) : trayMenu.Items.IndexOf(trayRestoreItem);
        if (insertIndex >= 0)
            trayMenu.Items.Insert(insertIndex + 1, trayQuickCommandItem);

        RefreshBackdropUi();
    }

    void ApplyLanguageV16()
    {
        QuickCommandButtonText.Text = Localization.T("Lệnh nhanh", "Quick Command");
        QuickCommandButton.ToolTip = Localization.T(
            $"Mở thanh lệnh nhanh ({quickCommandBinding.CanonicalText})",
            $"Open Quick Command palette ({quickCommandBinding.CanonicalText})");

        BackdropBarTitle.Text = Localization.T("Ambient Dimmer", "Ambient Dimmer");
        BackdropBarSubtitle.Text = Localization.T(
            "Phủ lớp nền tối Obsidian ngay sau cửa sổ game khi bật Wide View hoặc Custom Borderless.",
            "Places a dark Obsidian backdrop behind the game window during Wide View or Custom Borderless.");
        BackdropOpacityLabel.Text = Localization.T("Độ mờ", "Opacity");
        BackdropClickThroughCheck.Content = Localization.T("Xuyên chuột", "Click-through");

        SettingsQuickCommandKeyLabel.Text = Localization.T("Phím tắt Lệnh nhanh", "Quick Command Shortcut");
        SettingsQuickCommandKeyHint.Text = Localization.T(
            "Mở thanh lệnh nổi chuyển nhanh chế độ & preset (mặc định Ctrl+Alt+Space).",
            "Open floating command palette for presets & modes (default Ctrl+Alt+Space).");
        ResetQuickCommandHotkeyButton.ToolTip = Localization.T("Đặt lại mặc định", "Reset to default");

        if (trayQuickCommandItem != null)
            trayQuickCommandItem.Text = Localization.T($"Lệnh nhanh ({quickCommandBinding.CanonicalText})", $"Quick Command ({quickCommandBinding.CanonicalText})");

        RefreshBackdropUi();
    }

    void RegisterQuickCommandHotkeyOnInit()
    {
        if (hwnd == 0) return;
        canQuickCommandHotkey = Native.RegisterHotKey(hwnd, QuickCommandHotkey, quickCommandBinding.RegisterModifiers, quickCommandBinding.VirtualKey);
        if (!canQuickCommandHotkey)
            AppLogger.Warn($"RegisterHotKey failed for Quick Command shortcut {quickCommandBinding.CanonicalText}");
    }

    void UnregisterQuickCommandHotkey()
    {
        if (hwnd != 0 && canQuickCommandHotkey)
        {
            Native.UnregisterHotKey(hwnd, QuickCommandHotkey);
            canQuickCommandHotkey = false;
        }
    }

    void EditQuickCommandHotkeyClick(object sender, RoutedEventArgs e) =>
        ToggleHotkeyRecording(HotkeyTarget.QuickCommand, EditQuickCommandHotkeyButton);

    void ResetQuickCommandHotkeyClick(object sender, RoutedEventArgs e) =>
        SaveQuickCommandHotkey(HotkeyBinding.DefaultQuickCommand);

    void SaveQuickCommandHotkey(HotkeyBinding candidate)
    {
        if (candidate == toggleBinding || candidate == restoreBinding || candidate == frameHoldBinding
            || candidate == miniModeBinding || candidate == focusModeBinding)
        {
            string otherName = candidate == toggleBinding ? FooterToggleLabel.Text
                : candidate == restoreBinding ? FooterRestoreLabel.Text
                : candidate == frameHoldBinding ? SettingsFrameHoldKeyLabel.Text
                : candidate == miniModeBinding ? SettingsMiniModeKeyLabel.Text
                : SettingsFocusModeKeyLabel.Text;
            ShowHotkeyConflict(candidate, otherName);
            return;
        }

        var previous = quickCommandBinding;
        bool wasRegistered = canQuickCommandHotkey;
        if (hwnd != 0 && canQuickCommandHotkey)
            Native.UnregisterHotKey(hwnd, QuickCommandHotkey);

        bool registered = hwnd == 0 || Native.RegisterHotKey(hwnd, QuickCommandHotkey, candidate.RegisterModifiers, candidate.VirtualKey);
        if (!registered)
        {
            if (hwnd != 0 && wasRegistered)
                canQuickCommandHotkey = Native.RegisterHotKey(hwnd, QuickCommandHotkey, previous.RegisterModifiers, previous.VirtualKey);
            else
                canQuickCommandHotkey = false;

            AppLogger.Warn($"RegisterHotKey failed for updated Quick Command shortcut {candidate.CanonicalText}");
            recordingHotkey = HotkeyTarget.None;
            hotkeyValidationWarning = Localization.T(
                $"Phím tắt {candidate.CanonicalText} đang được ứng dụng khác dùng.",
                $"Shortcut {candidate.CanonicalText} is already in use by another app.");
            ShowToast(Localization.T("Không thể đăng ký phím tắt", "Could not register shortcut"));
            Refresh();
            return;
        }

        quickCommandBinding = candidate;
        canQuickCommandHotkey = registered;
        recordingHotkey = HotkeyTarget.None;
        hotkeyValidationWarning = null;
        AppLogger.Info($"Updated Quick Command shortcut to {candidate.CanonicalText}");
        SaveCurrentSettings();
        ApplyLanguageV16();
        ShowToast(Localization.T("Đã lưu phím tắt", "Shortcut saved"));
        Refresh();
    }

    AmbientBackdropOptions CurrentBackdropOptions() =>
        new(backdropEnabled, backdropOpacity, backdropClickThrough);

    void BackdropOptionsChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingBackdropUi) return;
        backdropEnabled = BackdropEnabledToggle.IsChecked == true;
        backdropClickThrough = BackdropClickThroughCheck.IsChecked != false;
        SaveCurrentSettings();
        SyncBackdropForActiveViewport();
        RefreshBackdropUi();
    }

    void BackdropOpacityChanged(object sender, RoutedPropertyChangedEventArgs<double> e)
    {
        if (initializing || updatingBackdropUi || BackdropOpacityValueText == null) return;
        double pct = Math.Clamp(Math.Round(e.NewValue), 10, 95);
        backdropOpacity = AmbientBackdropOptions.ClampOpacity(pct / 100.0);
        BackdropOpacityValueText.Text = $"{(int)pct}%";
        SaveCurrentSettings();
        if (backdropService?.CurrentState.IsVisible == true)
            backdropService.UpdateOptions(CurrentBackdropOptions());
        else
            SyncBackdropForActiveViewport();
    }

    void SyncBackdropForActiveViewport()
    {
        if (backdropService == null) return;
        if (!backdropEnabled || miniModeSession?.IsActive == true || viewportChild == null)
        {
            backdropService.Hide(!backdropEnabled ? "disabled" : miniModeSession?.IsActive == true ? "mini_mode" : "inactive");
            return;
        }

        nint targetHwnd = activeSessionOwner == ActiveSessionOwner.CustomBorderless
            ? activeCustomHwnd
            : ViewportSession.FindTarget().Hwnd;

        if (targetHwnd == 0)
        {
            backdropService.Hide("missing_target");
            return;
        }

        backdropService.ShowForTarget(targetHwnd, CurrentBackdropOptions());
    }

    void HideBackdrop(string reason = "restore")
    {
        try { backdropService?.Hide(reason); } catch { }
    }

    void RefreshBackdropUi()
    {
        if (BackdropStatusPill == null || BackdropStatusText == null) return;
        bool visible = backdropService?.CurrentState.IsVisible == true;
        if (visible)
        {
            BackdropStatusPill.Background = BackdropActiveBg;
            BackdropStatusPill.BorderBrush = BackdropActiveBorder;
            BackdropStatusText.Foreground = BackdropActiveFg;
            BackdropStatusText.Text = Localization.T($"Đang bật · {(int)Math.Round(backdropOpacity * 100)}%", $"Active · {(int)Math.Round(backdropOpacity * 100)}%");
        }
        else if (backdropEnabled)
        {
            BackdropStatusPill.Background = BackdropIdleBg;
            BackdropStatusPill.BorderBrush = BackdropIdleBorder;
            BackdropStatusText.Foreground = Brush("#A8C5E5");
            BackdropStatusText.Text = Localization.T("Sẵn sàng", "Ready");
        }
        else
        {
            BackdropStatusPill.Background = BackdropIdleBg;
            BackdropStatusPill.BorderBrush = BackdropIdleBorder;
            BackdropStatusText.Foreground = BackdropIdleFg;
            BackdropStatusText.Text = Localization.T("Đang tắt", "Off");
        }
    }

    void OpenQuickCommandClick(object sender, RoutedEventArgs e) => OpenQuickCommandPalette();

    void OpenQuickCommandPalette()
    {
        nint prevFg = GetForegroundWindowV16();

        // Safety gate: release cursor confinement before showing Quick Command so user is never trapped.
        if (focusModeSession?.CurrentStatus.State is FocusModeState.Locked or FocusModeState.Arming or FocusModeState.Activating)
            HandleFocusModeRelease("quick_command");

        var items = BuildQuickCommandItems();
        var ctx = new QuickCommandPaletteContext(
            SearchPlaceholder: Localization.T("Gõ lệnh hoặc chọn nhanh (VD: 64:9, mini, focus, dimmer, khôi phục)...", "Type a command or preset (e.g. 64:9, mini, focus, dimmer, restore)..."),
            EmptyStateText: Localization.T("Không tìm thấy lệnh phù hợp.", "No matching commands."),
            FooterHintText: Localization.T("↑↓ Chọn  ·  Enter Chạy  ·  1–9 Nhanh  ·  Esc Đóng", "↑↓ Navigate  ·  Enter Run  ·  1–9 Quick  ·  Esc Close"),
            PreviousForegroundHwnd: prevFg,
            Items: items);

        QuickCommandWindow.ShowPalette(ctx);
    }

    IReadOnlyList<QuickCommandItem> BuildQuickCommandItems()
    {
        var items = new List<QuickCommandItem>(24);
        bool ptActive = viewportChild != null && activeSessionOwner == ActiveSessionOwner.PlayTogether;
        bool miniActive = miniModeSession?.IsActive == true;
        bool focusConfined = focusModeSession?.CurrentStatus.State is FocusModeState.Locked or FocusModeState.Arming or FocusModeState.Activating;
        bool backdropVisible = backdropService?.CurrentState.IsVisible == true;

        var p64 = ViewportSession.ComputePreset(ptMonitorW, 64, 9);
        var p163 = ViewportSession.ComputePreset(ptMonitorW, 16, 3);
        var p32 = ViewportSession.ComputePreset(ptMonitorW, 32, 9);

        void AddViewportPreset(string id, string title, string subtitle, string keywords, int w, int h)
        {
            string label = $"{w}×{h}";
            bool isActive = ptActive && string.Equals(appliedPtLabel, label, StringComparison.OrdinalIgnoreCase);
            items.Add(new QuickCommandItem(
                id, QuickCommandCategory.Viewport, title, subtitle, keywords,
                isActive ? Localization.T("Đang dùng", "Active") : label,
                isActive,
                () => ApplyPtPresetFromQuickCommand(w, h)));
        }

        AddViewportPreset("pt-64-9",
            Localization.T("Wide View 64:9 (Mê cung / Tối đa)", "Wide View 64:9 (Maze / Max)"),
            Localization.T($"Play Together không viền {p64.Width}×{p64.Height}", $"Play Together borderless {p64.Width}×{p64.Height}"),
            "wide view 64:9 me cung maze ultra play together", p64.Width, p64.Height);

        AddViewportPreset("pt-16-3",
            Localization.T("Wide View 16:3 (Cân bằng)", "Wide View 16:3 (Balanced)"),
            Localization.T($"Play Together không viền {p163.Width}×{p163.Height}", $"Play Together borderless {p163.Width}×{p163.Height}"),
            "wide view 16:3 balanced can bang play together", p163.Width, p163.Height);

        AddViewportPreset("pt-32-9",
            Localization.T("Wide View 32:9 (Plaza / Rộng)", "Wide View 32:9 (Plaza / Wide)"),
            Localization.T($"Play Together không viền {p32.Width}×{p32.Height}", $"Play Together borderless {p32.Width}×{p32.Height}"),
            "wide view 32:9 plaza wide play together", p32.Width, p32.Height);

        for (int i = 0; i < ptProfiles.Count; i++)
        {
            var prof = ptProfiles[i];
            AddViewportPreset($"pt-saved-{i}",
                Localization.T($"Preset: {prof.Name}", $"Preset: {prof.Name}"),
                Localization.T($"Preset đã lưu · {prof.Width}×{prof.Height}", $"Saved preset · {prof.Width}×{prof.Height}"),
                $"preset saved {prof.Name} {prof.Width} {prof.Height}", prof.Width, prof.Height);
        }

        items.Add(new QuickCommandItem(
            "mini-toggle", QuickCommandCategory.MiniMode,
            miniActive ? Localization.T("Tắt Mini Mode", "Exit Mini Mode") : Localization.T("Bật Mini Mode", "Enter Mini Mode"),
            Localization.T("Thu nhỏ & ghim cửa sổ Play Together lên trên cùng", "Resize & pin Play Together window always on top"),
            "mini mode pin thu nho ghim afk",
            miniActive ? Localization.T("Đang bật", "On") : miniModeBinding.CanonicalText,
            miniActive,
            HandleMiniModeToggle));

        void AddSnap(string id, MiniModeSnapPosition pos, string vi, string en, string kw)
        {
            bool active = miniActive && miniModeSession?.Config.SnapPosition == pos;
            items.Add(new QuickCommandItem(
                id, QuickCommandCategory.MiniMode,
                Localization.T($"Smart Snap: {vi}", $"Smart Snap: {en}"),
                Localization.T("Ghim cửa sổ Mini Mode về vị trí chọn", "Snap Mini Mode window to this position"),
                $"smart snap mini position vi tri {kw}",
                active ? Localization.T("Đang dùng", "Active") : null,
                active,
                () => ApplySmartSnapFromQuickCommand(pos)));
        }

        AddSnap("snap-tl", MiniModeSnapPosition.TopLeft, "Góc trên trái", "Top Left", "top left tren trai");
        AddSnap("snap-tr", MiniModeSnapPosition.TopRight, "Góc trên phải", "Top Right", "top right tren phai");
        AddSnap("snap-bl", MiniModeSnapPosition.BottomLeft, "Góc dưới trái", "Bottom Left", "bottom left duoi trai");
        AddSnap("snap-br", MiniModeSnapPosition.BottomRight, "Góc dưới phải", "Bottom Right", "bottom right duoi phai");
        AddSnap("snap-center", MiniModeSnapPosition.Center, "Chính giữa", "Center", "center giua");

        items.Add(new QuickCommandItem(
            "focus-toggle", QuickCommandCategory.FocusMode,
            focusConfined ? Localization.T("Nhả chuột (Focus Mode)", "Release Cursor (Focus Mode)") : Localization.T("Bật/Tắt Focus Mode", "Toggle Focus Mode"),
            Localization.T("Giới hạn con trỏ chuột trong cửa sổ game hoặc màn hình", "Confine cursor to game window or monitor"),
            "focus mode khoa chuot cursor lock tap trung",
            focusConfined ? Localization.T("Đang khóa", "Locked") : focusModeBinding.CanonicalText,
            focusConfined,
            HandleFocusModeHotkey));

        items.Add(new QuickCommandItem(
            "backdrop-toggle", QuickCommandCategory.Backdrop,
            backdropEnabled ? Localization.T("Tắt Ambient Dimmer", "Turn Off Ambient Dimmer") : Localization.T("Bật Ambient Dimmer", "Turn On Ambient Dimmer"),
            Localization.T($"Lớp nền tối Obsidian phía sau game ({(int)Math.Round(backdropOpacity * 100)}%)", $"Obsidian dark backdrop behind game ({(int)Math.Round(backdropOpacity * 100)}%)"),
            "ambient dimmer backdrop nen toi cinema focus",
            backdropVisible ? Localization.T("Đang phủ", "Active") : (backdropEnabled ? Localization.T("Sẵn sàng", "Ready") : Localization.T("Tắt", "Off")),
            backdropVisible,
            () => SetBackdropFromQuickCommand(!backdropEnabled, null)));

        foreach (int pct in new[] { 60, 80, 95 })
        {
            double op = pct / 100.0;
            bool isCurrent = backdropEnabled && Math.Abs(backdropOpacity - op) < 0.03;
            items.Add(new QuickCommandItem(
                $"backdrop-{pct}", QuickCommandCategory.Backdrop,
                Localization.T($"Ambient Dimmer: Độ mờ {pct}%", $"Ambient Dimmer: {pct}% Opacity"),
                Localization.T("Bật và đặt nhanh độ tối của lớp nền sau game", "Enable and set backdrop dim level"),
                $"ambient dimmer backdrop opacity do mo {pct}",
                isCurrent ? Localization.T("Đang chọn", "Selected") : $"{pct}%",
                isCurrent,
                () => SetBackdropFromQuickCommand(true, op)));
        }

        items.Add(new QuickCommandItem(
            "inspector-open", QuickCommandCategory.Tools,
            Localization.T("Mở Game Window Inspector", "Open Game Window Inspector"),
            Localization.T("Xem thông số cửa sổ, DPI, màn hình và xuất chẩn đoán", "Inspect window bounds, DPI, monitor and export diagnostics"),
            "inspector phan tich cua so diagnostics",
            Localization.T("Công cụ", "Tool"),
            inspectorWindow?.IsVisible == true,
            OpenWindowInspector));

        items.Add(new QuickCommandItem(
            "restore-all", QuickCommandCategory.Recovery,
            Localization.T("Khôi phục khẩn cấp (Emergency Restore)", "Emergency Restore All"),
            Localization.T("Khôi phục cửa sổ, màn hình, chuột và tắt toàn bộ chế độ", "Restore windows, display mode, cursor and disable all modes"),
            "restore khoi phuc emergency reset tat het",
            restoreBinding.CanonicalText,
            false,
            HandleRestoreAll));

        return items;
    }

    void ApplyPtPresetFromQuickCommand(int width, int height)
    {
        if (miniModeSession?.IsActive == true)
        {
            miniModeSession.Restore();
            RefreshMiniModeUi();
        }
        initializing = true;
        WidthInput.Text = width.ToString();
        HeightInput.Text = height.ToString();
        initializing = false;
        viewportError = null;
        UpdateSizePreview();
        _ = ChangeViewport(restoreOnly: false, forCustomGame: false);
    }

    void ApplySmartSnapFromQuickCommand(MiniModeSnapPosition pos)
    {
        if (miniModeSession == null) return;
        miniModeSession.SetSnapPosition(pos);
        if (!miniModeSession.IsActive)
            HandleMiniModeToggle();
        else
            RefreshMiniModeUi();
        SaveCurrentSettings();
    }

    void SetBackdropFromQuickCommand(bool enabled, double? opacity)
    {
        backdropEnabled = enabled;
        if (opacity.HasValue)
            backdropOpacity = AmbientBackdropOptions.ClampOpacity(opacity.Value);

        updatingBackdropUi = true;
        BackdropEnabledToggle.IsChecked = backdropEnabled;
        BackdropOpacitySlider.Value = Math.Clamp(Math.Round(backdropOpacity * 100.0), 10, 95);
        BackdropOpacityValueText.Text = $"{(int)Math.Round(backdropOpacity * 100.0)}%";
        updatingBackdropUi = false;

        SaveCurrentSettings();
        SyncBackdropForActiveViewport();
        RefreshBackdropUi();
    }

    void DisposeV16()
    {
        try { UnregisterQuickCommandHotkey(); } catch { }
        try { backdropService?.Dispose(); } catch { }
    }

    static int RunV16SelfCheck()
    {
        try
        {
            var (bdOk, bdMsg) = AmbientBackdropService.RunSelfCheck();
            if (!bdOk)
            {
                Console.Error.WriteLine($"V16_SELF_CHECK_FAIL backdrop: {bdMsg}");
                return 1;
            }

            var (qcOk, qcMsg) = QuickCommandCatalog.RunSelfCheck();
            if (!qcOk)
            {
                Console.Error.WriteLine($"V16_SELF_CHECK_FAIL quickcmd: {qcMsg}");
                return 1;
            }

            if (!HotkeyBinding.TryParse("Ctrl+Alt+Space", out var spaceKey) || spaceKey.VirtualKey != HotkeyBinding.VkSpace)
            {
                Console.Error.WriteLine("V16_SELF_CHECK_FAIL hotkey: Ctrl+Alt+Space parse failed");
                return 1;
            }

            var normDefault = HotkeyBinding.NormalizeQuickCommand(
                null, HotkeyBinding.DefaultToggle, HotkeyBinding.DefaultRestore,
                HotkeyBinding.DefaultFrameHold, HotkeyBinding.DefaultMiniMode, HotkeyBinding.DefaultFocusMode);
            if (normDefault != HotkeyBinding.DefaultQuickCommand)
            {
                Console.Error.WriteLine($"V16_SELF_CHECK_FAIL hotkey: expected default Ctrl+Alt+Space, got {normDefault.CanonicalText}");
                return 1;
            }

            var normConflict = HotkeyBinding.NormalizeQuickCommand(
                "Ctrl+Alt+Space", spaceKey, HotkeyBinding.DefaultRestore,
                HotkeyBinding.DefaultFrameHold, HotkeyBinding.DefaultMiniMode, HotkeyBinding.DefaultFocusMode);
            if (normConflict == spaceKey || normConflict.CanonicalText != "Ctrl+Alt+P")
            {
                Console.Error.WriteLine($"V16_SELF_CHECK_FAIL hotkey: conflict fallback failed ({normConflict.CanonicalText})");
                return 1;
            }

            var defaults = new ViewportSession.SavedSettings(2560, 360);
            if (defaults.BackdropEnabled || Math.Abs(defaults.BackdropOpacity - 0.80) > 0.001 || !defaults.BackdropClickThrough)
            {
                Console.Error.WriteLine("V16_SELF_CHECK_FAIL settings: unexpected Backdrop defaults");
                return 1;
            }

            var hiDpiWork = new Rect(0, 0, 1706.67, 1018.67);
            var hiDpiBounds = UI.WindowPlacementHelper.ComputeStartupBounds(hiDpiWork, null);
            var laptopWork = new Rect(0, 0, 1536, 825.6);
            var laptopBounds = UI.WindowPlacementHelper.ComputeStartupBounds(laptopWork, null);
            if (hiDpiBounds.Height != UI.WindowPlacementHelper.PreferredHeight
                || hiDpiBounds.Top + hiDpiBounds.Height > hiDpiWork.Bottom
                || laptopBounds.Height > laptopWork.Height * 0.94 + 0.01
                || laptopBounds.Top + laptopBounds.Height > laptopWork.Bottom)
            {
                Console.Error.WriteLine($"V16_SELF_CHECK_FAIL startup_bounds: hiDpi={hiDpiBounds}, laptop={laptopBounds}");
                return 1;
            }

            Console.WriteLine($"V16_SELF_CHECK_OK ({bdMsg}; {qcMsg})");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"V16_SELF_CHECK_FAIL exception: {ex.Message}");
            return 1;
        }
    }
}
