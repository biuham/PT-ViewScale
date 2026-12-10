using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Media;
using PTViewScale.FocusMode;
using PTViewScale.Views;
using PTViewScale.WindowInspection;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow
{
    const int FocusModeHotkey = 4;
    static readonly Brush FocusLockedBrush = Brush("#65D4BC"), FocusWarningBrush = Brush("#E0BD87"),
        FocusErrorBrush = Brush("#F87171");

    sealed record FocusModeComboItem(FocusConfinementMode Mode, string Label)
    {
        public override string ToString() => Label;
    }

    readonly WindowInspectionService windowInspectionService = new();
    FocusModeSession? focusModeSession;
    WindowInspectorWindow? inspectorWindow;

    HotkeyBinding focusModeBinding = HotkeyBinding.DefaultFocusMode;
    bool canFocusModeHotkey;
    bool focusModeEnabled;
    FocusConfinementMode focusConfinementMode = FocusConfinementMode.LockToGame;
    bool inspectorLiveMonitoringPref;
    double? savedInspectorWidth;
    double? savedInspectorHeight;
    bool updatingFocusModeUi;
    Forms.ToolStripMenuItem? trayInspectorItem;
    Forms.ToolStripMenuItem? trayReleaseCursorItem;

    void InitializeV15(ViewportSession.SavedSettings saved)
    {
        focusModeBinding = HotkeyBinding.NormalizeFocusMode(
            saved.FocusModeHotkey, toggleBinding, restoreBinding, frameHoldBinding, miniModeBinding);

        focusModeEnabled = saved.FocusModeEnabled;
        focusConfinementMode = Enum.TryParse<FocusConfinementMode>(saved.FocusModeConfinement, ignoreCase: true, out var parsedMode)
            ? parsedMode
            : FocusConfinementMode.LockToGame;
        inspectorLiveMonitoringPref = saved.InspectorLiveMonitoring;
        savedInspectorWidth = saved.InspectorWindowWidth;
        savedInspectorHeight = saved.InspectorWindowHeight;

        focusModeSession = new FocusModeSession(windowInspectionService);
        focusModeSession.StatusChanged += (_, _) => Dispatcher.BeginInvoke(RefreshFocusModeUi);
        focusModeSession.SetConfinementMode(focusConfinementMode);
        // Never auto-lock on startup/upgrade; only reflect user's enabled preference (default false).
        focusModeSession.SetEnabled(focusModeEnabled);

        updatingFocusModeUi = true;
        FocusModeCardToggle.IsChecked = CustomFocusModeToggle.IsChecked = SettingsFocusModeToggle.IsChecked = focusModeEnabled;
        PopulateFocusModeCombo();
        updatingFocusModeUi = false;

        trayInspectorItem = new Forms.ToolStripMenuItem("Window Inspector", null, (_, _) => Dispatcher.BeginInvoke(OpenWindowInspector));
        trayReleaseCursorItem = new Forms.ToolStripMenuItem("Release Cursor", null, (_, _) => Dispatcher.BeginInvoke(() => HandleFocusModeRelease("tray_release")))
        {
            Enabled = false
        };

        int insertIndex = trayMiniModeItem != null ? trayMenu.Items.IndexOf(trayMiniModeItem) : trayMenu.Items.IndexOf(trayRestoreItem);
        if (insertIndex >= 0)
        {
            trayMenu.Items.Insert(insertIndex + 1, trayReleaseCursorItem);
            trayMenu.Items.Insert(insertIndex + 2, trayInspectorItem);
        }
    }

    void PopulateFocusModeCombo()
    {
        var items = new[]
        {
            new FocusModeComboItem(FocusConfinementMode.FreeCursor, FocusModeLocalization.ModeLabel(FocusConfinementMode.FreeCursor)),
            new FocusModeComboItem(FocusConfinementMode.LockToGame, FocusModeLocalization.ModeLabel(FocusConfinementMode.LockToGame)),
            new FocusModeComboItem(FocusConfinementMode.LockToMonitor, FocusModeLocalization.ModeLabel(FocusConfinementMode.LockToMonitor))
        };
        FocusModeCombo.ItemsSource = CustomFocusModeCombo.ItemsSource = items;
        FocusModeCombo.SelectedItem = CustomFocusModeCombo.SelectedItem =
            items.FirstOrDefault(i => i.Mode == focusConfinementMode) ?? items[1];
    }

    void ApplyLanguageV15()
    {
        WindowInspectorButtonText.Text = Localization.T("Phân tích cửa sổ", "Window Inspector");
        FocusModeHeader.Text = CustomFocusTitle.Text = SettingsFocusModeGroupTitle.Text = Localization.T("Chế độ tập trung", "Focus Mode");
        FocusModeSubtitle.Text = Localization.T(
            "Giữ con trỏ trong cửa sổ game.",
            "Keep the cursor inside your game window.");
        FocusModeConfinementLabel.Text = CustomFocusConfinementLabel.Text = Localization.T("Chế độ giới hạn", "Confinement mode");
        FocusModeStatusPrefix.Text = CustomFocusStatusPrefix.Text = Localization.T("Trạng thái:", "Status:");

        updatingFocusModeUi = true;
        PopulateFocusModeCombo();
        updatingFocusModeUi = false;

        SettingsFocusModeToggleLabel.Text = Localization.T("Bật chế độ tập trung", "Enable Focus Mode");
        SettingsFocusModeToggleHint.Text = Localization.T(
            "Cho phép giới hạn con trỏ trong cửa sổ game hoặc màn hình (mặc định tắt).",
            "Allow confining the cursor to your game window or monitor (default off).");
        SettingsFocusModeKeyLabel.Text = Localization.T("Phím tắt Chế độ tập trung", "Focus Mode Hotkey");
        SettingsFocusModeKeyHint.Text = Localization.T(
            "Bật hoặc giải phóng giới hạn con trỏ chuột (mặc định Ctrl+Alt+F).",
            "Toggle or release cursor confinement (default Ctrl+Alt+F).");
        ResetFocusModeHotkeyButton.Content = "↺";
        ResetFocusModeHotkeyButton.ToolTip = Localization.T("Đặt lại mặc định", "Reset to default");

        SettingsDiagInspectorTitle.Text = Localization.T("Mở Phân tích cửa sổ", "Open Window Inspector");
        SettingsDiagInspectorHint.Text = Localization.T(
            "Kiểm tra HWND, kích thước, DPI và điều kiện hỗ trợ tính năng.",
            "Inspect HWND, geometry, DPI, and feature eligibility.");
        SettingsDiagCopyWinTitle.Text = Localization.T("Sao chép chẩn đoán cửa sổ", "Copy Window Diagnostics");
        SettingsDiagCopyWinHint.Text = Localization.T(
            "Sao chép báo cáo ẩn danh của cửa sổ game hiện tại.",
            "Copy a privacy-safe diagnostic report for the current game window.");

        if (trayInspectorItem != null)
            trayInspectorItem.Text = Localization.T("Mở Phân tích cửa sổ", "Open Window Inspector");
        if (trayReleaseCursorItem != null)
            trayReleaseCursorItem.Text = Localization.T("Giải phóng chuột", "Release Cursor");

        RefreshFocusModeKeycaps();
        RefreshFocusModeUi();
        inspectorWindow?.ApplyLanguage();
    }

    void RegisterFocusModeHotkeyOnInit()
    {
        if (hwnd == 0) return;
        canFocusModeHotkey = Native.RegisterHotKey(hwnd, FocusModeHotkey, focusModeBinding.RegisterModifiers, focusModeBinding.VirtualKey);
        if (!canFocusModeHotkey)
            AppLogger.Warn($"RegisterHotKey failed for Focus Mode shortcut {focusModeBinding.CanonicalText}");
    }

    void UnregisterFocusModeHotkey()
    {
        if (hwnd != 0 && canFocusModeHotkey)
        {
            Native.UnregisterHotKey(hwnd, FocusModeHotkey);
            canFocusModeHotkey = false;
        }
    }

    void EditFocusModeHotkeyClick(object sender, RoutedEventArgs e) =>
        ToggleHotkeyRecording(HotkeyTarget.FocusMode, EditFocusModeHotkeyButton);

    void ResetFocusModeHotkeyClick(object sender, RoutedEventArgs e) =>
        SaveFocusModeHotkey(HotkeyBinding.DefaultFocusMode);

    void SaveFocusModeHotkey(HotkeyBinding candidate)
    {
        if (candidate == toggleBinding || candidate == restoreBinding || candidate == frameHoldBinding || candidate == miniModeBinding)
        {
            string conflictWith = candidate == toggleBinding ? FooterToggleLabel.Text
                : candidate == restoreBinding ? FooterRestoreLabel.Text
                : candidate == frameHoldBinding ? SettingsFrameHoldKeyLabel.Text
                : SettingsMiniModeKeyLabel.Text;
            ShowHotkeyConflict(candidate, conflictWith);
            return;
        }

        // Release active cursor lock before re-registering hotkey.
        if (focusModeSession?.CurrentStatus.State is FocusModeState.Locked or FocusModeState.Arming)
            focusModeSession.Release("hotkey_rebind");

        var previous = focusModeBinding;
        bool wasRegistered = canFocusModeHotkey;
        if (hwnd != 0 && canFocusModeHotkey)
            Native.UnregisterHotKey(hwnd, FocusModeHotkey);

        bool registered = hwnd == 0 || Native.RegisterHotKey(hwnd, FocusModeHotkey, candidate.RegisterModifiers, candidate.VirtualKey);
        if (!registered)
        {
            // Restore previous hotkey if new registration fails so displayed hotkey always matches active hotkey.
            if (hwnd != 0 && wasRegistered)
                canFocusModeHotkey = Native.RegisterHotKey(hwnd, FocusModeHotkey, previous.RegisterModifiers, previous.VirtualKey);
            else
                canFocusModeHotkey = false;

            hotkeyValidationWarning = Localization.T(
                $"Không thể đăng ký phím tắt {candidate.CanonicalText} (đang bị ứng dụng khác dùng).",
                $"Could not register hotkey {candidate.CanonicalText} (already in use).");
            CancelHotkeyRecording();
            RefreshHotkeyFooter();
            return;
        }

        focusModeBinding = candidate;
        canFocusModeHotkey = registered;
        hotkeyValidationWarning = null;
        CancelHotkeyRecording();
        SaveCurrentSettings();
        RefreshFocusModeKeycaps();
        RefreshFocusModeUi();
        RefreshHotkeyFooter();
    }

    void FocusModeEnabledChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || updatingFocusModeUi) return;
        bool next = ((ToggleButton)sender).IsChecked == true;

        focusModeEnabled = next;
        updatingFocusModeUi = true;
        FocusModeCardToggle.IsChecked = CustomFocusModeToggle.IsChecked = SettingsFocusModeToggle.IsChecked = next;
        updatingFocusModeUi = false;

        RefreshFocusModeTarget();
        focusModeSession?.SetEnabled(next);
        SaveCurrentSettings();
        RefreshFocusModeUi();
    }

    void FocusModeComboChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingFocusModeUi) return;
        if (((ComboBox)sender).SelectedItem is not FocusModeComboItem item) return;

        focusConfinementMode = item.Mode;
        updatingFocusModeUi = true;
        FocusModeCombo.SelectedItem = CustomFocusModeCombo.SelectedItem = item;
        updatingFocusModeUi = false;
        focusModeSession?.SetConfinementMode(focusConfinementMode);
        SaveCurrentSettings();
        RefreshFocusModeUi();
    }

    void FocusModeActionClick(object sender, RoutedEventArgs e)
    {
        if (focusModeSession == null) return;
        var state = focusModeSession.CurrentStatus.State;

        if (state is FocusModeState.Locked or FocusModeState.Arming)
        {
            HandleFocusModeRelease("manual_button");
            return;
        }

        if (!CanActivateFocusMode(focusModeSession.CurrentStatus)) return;

        RefreshFocusModeTarget(explicitActivation: true);
        if (CanActivateFocusMode(focusModeSession.CurrentStatus))
            focusModeSession.Activate();
        RefreshFocusModeUi();
    }

    void HandleFocusModeHotkey()
    {
        if (focusModeSession == null) return;
        if (focusModeSession.CurrentStatus.State is FocusModeState.Locked or FocusModeState.Arming or FocusModeState.Activating)
        {
            HandleFocusModeRelease("manual_release");
            return;
        }
        if (ModeTabs.SelectedIndex == 1) return;
        RefreshFocusModeTarget(explicitActivation: true);
        focusModeSession.Activate();
        RefreshFocusModeUi();
    }

    void HandleFocusModeRelease(string reasonCode)
    {
        focusModeSession?.Release(reasonCode);
        RefreshFocusModeUi();
    }

    internal void ReleaseFocusModeForTransition(string reasonCode)
    {
        if (focusModeSession == null) return;
        if (focusModeSession.CurrentStatus.State is FocusModeState.Locked or FocusModeState.Arming or FocusModeState.Activating)
            focusModeSession.ReleaseForTransition(reasonCode);
    }

    internal void EmergencyReleaseFocusMode()
    {
        focusModeSession?.EmergencyRelease(forceSystemRelease: false);
        RefreshFocusModeUi();
    }

    (nint Hwnd, DetectedGameKind Kind) ResolveCurrentInspectorTarget()
    {
        if (ModeTabs.SelectedIndex == 1)
        {
            var val = lastMonitorSnapshot?.Valorant;
            if (val is { IsRunning: true, WindowHwnd: not 0 })
                return (val.WindowHwnd, DetectedGameKind.Valorant);
            return (0, DetectedGameKind.Valorant);
        }

        if (ModeTabs.SelectedIndex == 2)
        {
            if (CustomWindowCombo.SelectedItem is CustomWindowComboItem item)
                return (item.Window.Hwnd, DetectedGameKind.CustomGame);
            if (activeCustomHwnd != 0)
                return (activeCustomHwnd, DetectedGameKind.CustomGame);
            return (0, DetectedGameKind.CustomGame);
        }

        var (ptHwnd, _) = ViewportSession.FindTarget();
        return (ptHwnd, DetectedGameKind.PlayTogether);
    }

    FeatureEligibilityContext BuildEligibilityContext()
    {
        var fm = focusModeSession?.CurrentStatus;
        return new FeatureEligibilityContext(
            IsWideViewActive: viewportChild != null,
            IsMiniModeActive: miniModeSession?.IsActive == true,
            IsFrameHoldActive: frameHoldSession.IsHolding,
            IsDisplayTransitionActive: displayBusy || displayRestorePending,
            IsFocusModeEnabled: focusModeEnabled,
            FocusModeState: fm?.State.ToString() ?? "Disabled",
            FocusModeTargetClipRect: fm?.ActiveClipRect,
            IsCustomSelected: ModeTabs.SelectedIndex == 2 && CustomWindowCombo.SelectedItem is CustomWindowComboItem);
    }

    void RefreshFocusModeTarget(bool explicitActivation = false)
    {
        if (focusModeSession == null) return;

        bool transitionActive = viewportBusy || viewportRestorePending || displayBusy || displayRestorePending;
        focusModeSession.UpdateTransitionFlags(
            frameHoldActive: frameHoldSession.IsHolding,
            displayTransitionActive: displayBusy || displayRestorePending,
            modeTransitionActive: transitionActive);

        var status = focusModeSession.CurrentStatus;
        if (status.State is FocusModeState.Arming or FocusModeState.Activating or FocusModeState.Locked)
        {
            // A different Custom Game selection must cancel an armed or active lock without retargeting it.
            if (ModeTabs.SelectedIndex == 2 && ResolveCurrentInspectorTarget().Hwnd != status.TargetHwnd)
                ReleaseFocusModeForTransition("IdentityChanged");
            return;
        }
        if (status.State == FocusModeState.Releasing
            || (!explicitActivation && status.State is (FocusModeState.Suspended or FocusModeState.Error)))
            return;

        if (ModeTabs.SelectedIndex == 2)
        {
            var item = CustomWindowCombo.SelectedItem as CustomWindowComboItem;
            nint targetHwnd = item?.Window.Hwnd ?? activeCustomHwnd;
            if (targetHwnd == 0)
            {
                focusModeSession.SetTarget(null);
                return;
            }

            string processName = item?.Window.ProcessName ?? windowInspectionService.CaptureSnapshot(targetHwnd).Identity.ProcessName ?? string.Empty;
            bool isValorant = processName.Contains("VALORANT", StringComparison.OrdinalIgnoreCase)
                || string.Equals(processName, "RiotClientServices", StringComparison.OrdinalIgnoreCase)
                || string.Equals(processName, GetValorantProcessName(), StringComparison.OrdinalIgnoreCase);
            focusModeSession.SetTarget(isValorant
                ? new FocusTargetRequest(targetHwnd, DetectedGameKind.Valorant)
                : new FocusTargetRequest(targetHwnd, DetectedGameKind.CustomGame, AllowCustomGame: true));
        }
        else if (ModeTabs.SelectedIndex == 1)
        {
            var val = lastMonitorSnapshot?.Valorant;
            focusModeSession.SetTarget(val is { IsRunning: true, WindowHwnd: not 0 }
                ? new FocusTargetRequest(val.WindowHwnd, DetectedGameKind.Valorant, AllowCustomGame: false)
                : null);
        }
        else
        {
            var (ptHwnd, _) = ViewportSession.FindTarget();
            focusModeSession.SetTarget(ptHwnd != 0
                ? new FocusTargetRequest(ptHwnd, DetectedGameKind.PlayTogether, AllowCustomGame: false)
                : null);
        }
    }

    static bool CanActivateFocusMode(FocusModeStatus status) => status.Enabled
        && status.ConfinementMode != FocusConfinementMode.FreeCursor
        && status.State is FocusModeState.Ready or FocusModeState.Suspended;

    void RefreshFocusModeKeycaps()
    {
        foreach (var panel in new[] { FocusModeHotkeyPanel, CustomFocusHotkeyPanel })
        {
            RenderFrameHoldKeycaps(panel, focusModeBinding, minKeyWidth: 22);
            string label = Localization.T($"Phím tắt: {focusModeBinding.CanonicalText}", $"Hotkey: {focusModeBinding.CanonicalText}");
            panel.ToolTip = label;
            System.Windows.Automation.AutomationProperties.SetName(panel, label);
        }
    }

    void RefreshFocusModeUi()
    {
        if (focusModeSession == null) return;
        var st = focusModeSession.CurrentStatus;

        bool isLocked = st.State == FocusModeState.Locked;
        bool isArming = st.State == FocusModeState.Arming;
        bool isSuspended = st.State == FocusModeState.Suspended;
        bool isError = st.State == FocusModeState.Error;
        bool transitioning = st.State is FocusModeState.Activating or FocusModeState.Releasing;
        var accent = st.State switch
        {
            FocusModeState.Locked => FocusLockedBrush,
            FocusModeState.Error => FocusErrorBrush,
            FocusModeState.Arming or FocusModeState.Suspended => FocusWarningBrush,
            FocusModeState.Ready => DotReady,
            _ => DotMuted
        };

        FocusModeCard.BorderBrush = isLocked || isError || isArming || isSuspended ? accent : CardBorder;

        FocusModeIconBadge.Background = isLocked ? PillActiveBg : ActiveBg;
        FocusModeIconBadge.BorderBrush = accent;
        FocusModeIconPath.Stroke = accent;

        FocusModeStatusDot.Fill = accent;

        string stateLabel = isArming
            ? Localization.T($"Chuyển sang game ({st.ArmingSecondsRemaining}s)", $"Switch to game ({st.ArmingSecondsRemaining}s)")
            : FocusModeLocalization.StateLabel(st.State);
        FocusModeStatusText.Text = stateLabel;
        FocusModeStatusText.Foreground = accent;

        string? detail = isLocked
            ? (!string.IsNullOrWhiteSpace(st.TargetDisplayName)
                ? Localization.T($"Đích: {st.TargetDisplayName}", $"Target: {st.TargetDisplayName}") + $" · {FocusModeLocalization.ModeLabel(st.ConfinementMode)}"
                : FocusModeLocalization.ModeLabel(st.ConfinementMode))
            : (st.State is FocusModeState.Unavailable or FocusModeState.Suspended or FocusModeState.Error)
                ? FocusModeLocalization.FormatReasonMessage(st.ReasonCode)
                : null;

        if (!string.IsNullOrWhiteSpace(detail))
        {
            FocusModeReasonText.Text = detail;
            FocusModeReasonText.Visibility = Visibility.Visible;
        }
        else
        {
            FocusModeReasonText.Visibility = Visibility.Collapsed;
        }

        FocusModeCombo.IsEnabled = CustomFocusModeCombo.IsEnabled = !isLocked && !isArming && !transitioning;

        if (isLocked)
        {
            FocusModeActionButton.Content = Localization.T("Giải phóng chuột", "Release Cursor");
            FocusModeActionButton.IsEnabled = true;
            FocusModeActionButton.Background = PillActiveBg;
            FocusModeActionButton.BorderBrush = accent;
            FocusModeActionButton.Foreground = accent;
        }
        else if (isArming)
        {
            FocusModeActionButton.Content = Localization.T("Hủy chờ", "Cancel");
            FocusModeActionButton.IsEnabled = true;
            FocusModeActionButton.Background = PillWarnBg;
            FocusModeActionButton.BorderBrush = PillWarnBorder;
            FocusModeActionButton.Foreground = accent;
        }
        else
        {
            FocusModeActionButton.Content = transitioning ? stateLabel : Localization.T("Kích hoạt", "Activate");
            FocusModeActionButton.IsEnabled = CanActivateFocusMode(st);
            FocusModeActionButton.Background = FocusModeActionButton.IsEnabled ? ActiveBg : System.Windows.Media.Brushes.Transparent;
            FocusModeActionButton.BorderBrush = FocusModeActionButton.IsEnabled ? ActiveBorder : CardBorder;
            FocusModeActionButton.Foreground = accent;
        }

        CustomFocusStatusDot.Fill = FocusModeStatusDot.Fill;
        CustomFocusStateText.Text = stateLabel;
        CustomFocusStateText.Foreground = FocusModeStatusText.Foreground;
        CustomFocusModeCard.BorderBrush = FocusModeCard.BorderBrush;
        CustomFocusHint.Text = detail ?? string.Empty;
        CustomFocusHint.Visibility = FocusModeReasonText.Visibility;
        CustomFocusActionButton.Content = FocusModeActionButton.Content;
        CustomFocusActionButton.IsEnabled = FocusModeActionButton.IsEnabled;
        CustomFocusActionButton.Background = FocusModeActionButton.Background;
        CustomFocusActionButton.BorderBrush = FocusModeActionButton.BorderBrush;
        CustomFocusActionButton.Foreground = FocusModeActionButton.Foreground;

        if (trayReleaseCursorItem != null)
            trayReleaseCursorItem.Enabled = isLocked || isArming;
    }

    void OpenWindowInspectorClick(object sender, RoutedEventArgs e) => OpenWindowInspector();

    void OpenWindowInspector()
    {
        // Release active cursor lock if user opens Inspector so cursor is never trapped.
        if (focusModeSession?.CurrentStatus.State == FocusModeState.Locked)
            focusModeSession.Release("inspector_opened");

        if (inspectorWindow != null && inspectorWindow.IsLoaded)
        {
            if (inspectorWindow.WindowState == WindowState.Minimized)
                inspectorWindow.WindowState = WindowState.Normal;
            inspectorWindow.Activate();
            inspectorWindow.RefreshNow();
            return;
        }

        inspectorWindow = new WindowInspectorWindow(
            windowInspectionService,
            ResolveCurrentInspectorTarget,
            BuildEligibilityContext);

        if (savedInspectorWidth is > 720 and < 2400) inspectorWindow.Width = savedInspectorWidth.Value;
        if (savedInspectorHeight is > 520 and < 1800) inspectorWindow.Height = savedInspectorHeight.Value;

        inspectorWindow.Closed += (_, _) =>
        {
            if (inspectorWindow != null)
            {
                savedInspectorWidth = inspectorWindow.ActualWidth > 0 ? inspectorWindow.ActualWidth : inspectorWindow.Width;
                savedInspectorHeight = inspectorWindow.ActualHeight > 0 ? inspectorWindow.ActualHeight : inspectorWindow.Height;
                SaveCurrentSettings();
            }
            inspectorWindow = null;
        };

        inspectorWindow.Show();
    }

    void CopyWindowDiagnosticsClick(object sender, RoutedEventArgs e)
    {
        try
        {
            var (targetHwnd, kind) = ResolveCurrentInspectorTarget();
            var snap = windowInspectionService.CaptureSnapshot(targetHwnd, kind);
            var elig = FeatureEligibilityService.Evaluate(snap, BuildEligibilityContext());
            string report = InspectorDiagnosticsExporter.BuildTextReport(snap, elig, redactWindowTitle: true);
            Clipboard.SetText(report);
            ShowToast(Localization.T("Đã sao chép chẩn đoán cửa sổ.", "Window diagnostics copied."));
        }
        catch (Exception ex)
        {
            AppLogger.Warn($"CopyWindowDiagnostics failed: {ex.Message}");
            ShowToast(Localization.T("Không thể sao chép chẩn đoán.", "Could not copy diagnostics."));
        }
    }

    void DisposeV15()
    {
        try { UnregisterFocusModeHotkey(); } catch { }
        try { focusModeSession?.EmergencyRelease(forceSystemRelease: false); } catch { }
        try { focusModeSession?.Dispose(); } catch { }
        try { inspectorWindow?.Close(); } catch { }
    }

    // -------------------------------------------------------------------------
    // --v15-self-check: Logic + Native Fixture + Real Watchdog Crash Recovery
    // -------------------------------------------------------------------------

    sealed class MockCursorBackend : ICursorConfinementBackend
    {
        public ScreenRect VirtualDesktop { get; set; } = new(0, 0, 2560, 1440);
        public ScreenRect? CurrentClip { get; set; }
        public int ApplyCalls { get; private set; }
        public int ReleaseCalls { get; private set; }
        public bool FailApply { get; set; }

        public bool ApplyClip(ScreenRect rect)
        {
            ApplyCalls++;
            if (FailApply || !rect.IsValid) return false;
            CurrentClip = rect;
            return true;
        }

        public bool ReleaseClip()
        {
            ReleaseCalls++;
            CurrentClip = VirtualDesktop;
            return true;
        }

        public ScreenRect? GetCurrentClip() => CurrentClip ?? VirtualDesktop;
    }

    sealed class MockInspectionService : IWindowInspectionService
    {
        public WindowSnapshot Snapshot { get; set; } = null!;
        public bool IdentityValid { get; set; } = true;
        public ScreenRect VirtualDesktop { get; set; } = new(0, 0, 2560, 1440);
        public ScreenRect? ClipCursor { get; set; }

        public WindowSnapshot CaptureSnapshot(nint hwnd, DetectedGameKind? gameKindHint = null, CursorSnapshotInfo? cursorOverride = null) => Snapshot;
        public bool VerifyTargetIdentity(nint hwnd, uint expectedPid, string? expectedStartTimeUtc, string? expectedClassName) => IdentityValid;
        public ScreenRect? TryGetCurrentClipCursor() => ClipCursor ?? VirtualDesktop;
        public ScreenRect GetVirtualDesktopBounds() => VirtualDesktop;
        public IReadOnlyList<CandidateWindow> ListSelectableWindows() => [];
    }

    static WindowSnapshot MakeFixtureSnapshot(
        nint hwnd = 0x12345,
        DetectedGameKind kind = DetectedGameKind.PlayTogether,
        WindowModeKind mode = WindowModeKind.Windowed,
        bool isForeground = true,
        bool isMinimized = false,
        bool hasCaption = true,
        ScreenRect? clientBounds = null,
        ScreenRect? monitorBounds = null,
        ScreenRect? workingArea = null,
        ScreenRect? virtualDesktop = null,
        ScreenRect? currentClip = null,
        uint? dpi = 96)
    {
        var vd = virtualDesktop ?? new ScreenRect(0, 0, 2560, 1440);
        var mon = monitorBounds ?? new ScreenRect(0, 0, 2560, 1440);
        var wa = workingArea ?? new ScreenRect(0, 0, 2560, 1400);
        var client = clientBounds ?? new ScreenRect(320, 180, 2240, 1260);
        var outer = new ScreenRect(client.Left - 8, client.Top - 31, client.Right + 8, client.Bottom + 8);
        return new WindowSnapshot(
            TimestampUtc: DateTimeOffset.UtcNow,
            Identity: new WindowIdentityInfo(hwnd, 4242, kind == DetectedGameKind.Valorant ? "VALORANT-Win64-Shipping" : "PlayTogether", "Fixture Window", "UnityWndClass", "2026-12-02T00:00:00Z", true, kind, false),
            Geometry: new WindowGeometryInfo(outer, outer, client, client.Width, client.Height, client.Height > 0 ? (double)client.Width / client.Height : null, outer.Height > 0 ? (double)outer.Width / outer.Height : null),
            State: new WindowStateInfo(true, isMinimized, mode == WindowModeKind.Maximized, isForeground, false, hasCaption, hasCaption, hasCaption, false, mode, mode == WindowModeKind.FullscreenLikeUnknown),
            Monitor: new MonitorSnapshotInfo("MON1", @"\\.\DISPLAY1", "Test Monitor", mon, wa, mon.Width, mon.Height, 144, true, dpi, dpi.HasValue ? (int)Math.Round(dpi.Value * 100.0 / 96.0) : null),
            Cursor: new CursorSnapshotInfo(currentClip ?? vd, vd, false, "Ready", null, "none"),
            AvailableFields: ["Hwnd", "ClientBounds"],
            UnknownFields: [],
            InspectionErrorCode: null);
    }

    static int RunV15SelfCheck()
    {
        static void Assert(bool cond, string name)
        {
            if (!cond) throw new InvalidOperationException($"FAIL: {name}");
            Console.WriteLine($"PASS: {name}");
        }

        try
        {
            var workArea = new Rect(-1920, -40, 1920, 1040);
            var initial = UI.WindowPlacementHelper.ComputeStartupBounds(workArea, null);
            var upgradedBounds = UI.WindowPlacementHelper.ComputeStartupBounds(workArea,
                new UI.WindowPlacementHelper.Placement(-1500, 300, 1200, 700, 2));
            var v3UpgradedBounds = UI.WindowPlacementHelper.ComputeStartupBounds(workArea,
                new UI.WindowPlacementHelper.Placement(-1500, 80, 1399, 867, 3));
            var resizedBounds = UI.WindowPlacementHelper.ComputeStartupBounds(workArea,
                new UI.WindowPlacementHelper.Placement(-1500, 10, 880, 640, UI.WindowPlacementHelper.CurrentLayoutVersion));
            var smallBounds = UI.WindowPlacementHelper.ComputeStartupBounds(new Rect(0, 24, 800, 600), null);
            Assert(initial is { Width: 1440, Height: 924, Left: -1680, Top: 18 }
                && upgradedBounds is { Width: 1360, Height: 924, Left: -1500, Top: 18 }
                && v3UpgradedBounds is { Width: 1399, Height: 924, Left: -1500, Top: 18 }
                && resizedBounds is { Width: 880, Height: 640 }
                && smallBounds is { Width: 800, Height: 600, Left: 0, Top: 24 },
                "Startup bounds: center defaults, migrate v2/v3 once, preserve v4 resize, fit small work area");

            // WI-01 & WI-02: Real native inspection on desktop/shell or invalid HWND + geometry/DPI
            var realInspector = new WindowInspectionService();
            var vd = realInspector.GetVirtualDesktopBounds();
            Assert(vd.IsValid, "WI-01/02 virtual desktop bounds valid");
            var invalidSnap = realInspector.CaptureSnapshot(0);
            Assert(!invalidSnap.Identity.IsWindowValid && invalidSnap.InspectionErrorCode == "TargetNotFound", "WI-04 invalid HWND safe handling");

            // WI-03: Feature eligibility diagnostics
            var ptWinSnap = MakeFixtureSnapshot(mode: WindowModeKind.Windowed, isForeground: false, hasCaption: true);
            var ctxDefault = new FeatureEligibilityContext(false, false, false, false, true, "Ready", null, false);
            var eligBg = FeatureEligibilityService.Evaluate(ptWinSnap, ctxDefault);
            var fhBg = eligBg.First(e => e.FeatureKey == "frame_hold");
            Assert(fhBg.Status == FeatureEligibilityStatus.RequiresForeground && fhBg.IsSupportedByWindow && !fhBg.CanActivateNow,
                "WI-03 Frame Hold distinguishes supported vs requires foreground");
            var ssNoMini = eligBg.First(e => e.FeatureKey == "smart_snap");
            Assert(ssNoMini.Status == FeatureEligibilityStatus.RequiresMiniMode && ssNoMini.ReasonCode == "RequiresMiniMode",
                "WI-03 Smart Snap requires Mini Mode");

            var borderlessSnap = MakeFixtureSnapshot(mode: WindowModeKind.BorderlessWindow, hasCaption: false);
            var fhNoTitle = FeatureEligibilityService.Evaluate(borderlessSnap, ctxDefault).First(e => e.FeatureKey == "frame_hold");
            Assert(fhNoTitle.Status == FeatureEligibilityStatus.Unavailable && fhNoTitle.ReasonCode == "MissingTitleBar",
                "WI-03 Frame Hold detects missing title bar on borderless");

            // WI-05: Privacy-safe diagnostics export
            string txtRedacted = InspectorDiagnosticsExporter.BuildTextReport(ptWinSnap, eligBg, redactWindowTitle: true);
            string jsonExport = InspectorDiagnosticsExporter.BuildJsonReport(ptWinSnap, eligBg, redactWindowTitle: false);
            Assert(txtRedacted.Contains("[REDACTED]") && !txtRedacted.Contains(Environment.MachineName, StringComparison.OrdinalIgnoreCase),
                "WI-05 TXT export privacy & title redaction");
            Assert(jsonExport.Contains("\"FeatureEligibility\"") || jsonExport.Contains("frame_hold"),
                "WI-05 JSON export valid");

            // FM-01: Default safety (disabled by default; legacy settings upgrade keeps FocusModeEnabled = false)
            var upgraded = new ViewportSession.SavedSettings();
            Assert(!upgraded.FocusModeEnabled, "FM-01 default FocusModeEnabled is false");

            var mockInsp = new MockInspectionService();
            var mockBackend = new MockCursorBackend();
            using var session = new FocusModeSession(mockInsp, mockBackend, enableWatchdog: false);
            Assert(session.CurrentStatus.State == FocusModeState.Disabled && mockBackend.ApplyCalls == 0,
                "FM-01 session starts Disabled with 0 ClipCursor calls");

            // FM-02: Lock to Game (client area)
            var clientRect = new ScreenRect(320, 180, 2240, 1260);
            mockInsp.Snapshot = MakeFixtureSnapshot(clientBounds: clientRect, isForeground: true);
            session.SetEnabled(true);
            session.SetConfinementMode(FocusConfinementMode.LockToGame);
            session.SetTarget(new FocusTargetRequest(0x12345, DetectedGameKind.PlayTogether, false));
            var lockedGame = session.Activate();
            Assert(lockedGame.State == FocusModeState.Locked && mockBackend.CurrentClip == clientRect,
                "FM-02 Lock to Game confines to exact client rect");

            // FM-04: Manual release + idempotency
            var rel1 = session.Release("manual_release");
            var rel2 = session.Release("manual_release");
            Assert(rel1.State == FocusModeState.Ready && rel2.State == FocusModeState.Ready && mockBackend.CurrentClip == mockBackend.VirtualDesktop,
                "FM-04 manual release idempotent");

            // FM-03: Lock to Monitor (monitor bounds, NOT working area!)
            var monRect = new ScreenRect(-1920, 0, 0, 1080);
            var workRect = new ScreenRect(-1920, 0, 0, 1040);
            mockInsp.VirtualDesktop = new ScreenRect(-1920, 0, 2560, 1440);
            mockBackend.VirtualDesktop = mockInsp.VirtualDesktop;
            mockBackend.CurrentClip = mockInsp.VirtualDesktop;
            mockInsp.Snapshot = MakeFixtureSnapshot(
                clientBounds: new ScreenRect(-1600, 100, -320, 820),
                monitorBounds: monRect,
                workingArea: workRect,
                virtualDesktop: mockInsp.VirtualDesktop,
                dpi: 144);
            session.SetConfinementMode(FocusConfinementMode.LockToMonitor);
            var lockedMon = session.Activate();
            Assert(lockedMon.State == FocusModeState.Locked && mockBackend.CurrentClip == monRect && mockBackend.CurrentClip != workRect,
                "FM-03 & FM-09 Lock to Monitor uses negative-coord monitor bounds (not working area) at 150% DPI");

            // FM-07: Feature transition release (Smart Snap / Frame Hold / Wide View / Mini Mode)
            var transRel = session.ReleaseForTransition("smart_snap_reposition");
            Assert(transRel.State == FocusModeState.Suspended && mockBackend.CurrentClip == mockBackend.VirtualDesktop,
                "FM-07 transition release suspends without auto-relock");

            // FM-08: External clip conflict detection (refuses activation without fighting)
            mockBackend.CurrentClip = new ScreenRect(100, 100, 900, 700);
            mockInsp.ClipCursor = mockBackend.CurrentClip;
            var conflictAttempt = session.Activate();
            Assert(conflictAttempt.State != FocusModeState.Locked && conflictAttempt.ExternalConflictDetected,
                "FM-08 external clip conflict refused without fighting");
            mockBackend.CurrentClip = mockBackend.VirtualDesktop;
            mockInsp.ClipCursor = mockBackend.VirtualDesktop;

            // FM-09: Invalid rect & Fullscreen-like unknown refused
            var invalidRectSnap = MakeFixtureSnapshot(clientBounds: new ScreenRect(10, 10, 20, 20));
            Assert(CursorConfinementService.ComputeTargetClipRect(invalidRectSnap, FocusConfinementMode.LockToGame) == null,
                "FM-09 invalid/tiny rect rejected");
            mockInsp.Snapshot = MakeFixtureSnapshot(mode: WindowModeKind.FullscreenLikeUnknown);
            session.SetConfinementMode(FocusConfinementMode.LockToGame);
            var fsRefuse = session.Activate();
            Assert(fsRefuse.State == FocusModeState.Unavailable && fsRefuse.ReasonCode == "FullscreenModeUnknown",
                "FM-09 unknown fullscreen refused");

            // FM-06 & FM-10: Real --cursor-watchdog child process handshake, clean release, and real crash-recovery exit!
            string? exe = Environment.ProcessPath;
            Assert(!string.IsNullOrWhiteSpace(exe) && File.Exists(exe), "FM-06 executable path available");

            // 1) Normal ARM -> READY -> RELEASE -> clean exit
            using (var wd = new CursorRecoveryWatchdog())
            {
                bool unexpectedFired = false;
                bool armed = wd.StartAndArm("tok-normal-01", new ScreenRect(100, 100, 500, 500), _ => unexpectedFired = true);
                Assert(armed && wd.IsRunning, "FM-06/FM-10 real --cursor-watchdog handshake READY");
                wd.NotifyActive("tok-normal-01", new ScreenRect(100, 100, 500, 500));
                wd.ReleaseAndStop("tok-normal-01");
                Assert(!wd.IsRunning && !unexpectedFired, "FM-06 real --cursor-watchdog clean RELEASE exit");
            }

            // 2) Real parent-crash simulation: spawn a short-lived parent process, arm --cursor-watchdog against that parent PID, kill parent, verify watchdog exits cleanly!
            using (var dummyParent = Process.Start(new ProcessStartInfo("powershell.exe", "-NoProfile -Command \"Start-Sleep -Seconds 30\"")
            {
                UseShellExecute = false,
                CreateNoWindow = true
            })!)
            {
                string? dummyStartUtc = Native.TryGetProcessStartTimeUtc((uint)dummyParent.Id);
                Assert(!string.IsNullOrWhiteSpace(dummyStartUtc), "FM-06 dummy parent start time readable");

                using var wdProc = Process.Start(new ProcessStartInfo(exe!, CursorRecoveryWatchdog.WatchdogArgument)
                {
                    UseShellExecute = false,
                    CreateNoWindow = true,
                    RedirectStandardInput = true,
                    RedirectStandardOutput = true
                })!;

                wdProc.StandardInput.WriteLine($"ARM tok-crash-02 {dummyParent.Id} {dummyStartUtc} 120 120 520 520");
                wdProc.StandardInput.Flush();
                string? readyReply = wdProc.StandardOutput.ReadLineAsync().WaitAsync(TimeSpan.FromSeconds(3)).GetAwaiter().GetResult();
                Assert(readyReply == "READY tok-crash-02", "FM-06 crash-test watchdog READY");

                dummyParent.Kill(entireProcessTree: true);
                dummyParent.WaitForExit(3000);

                bool wdExitedCleanly = wdProc.WaitForExit(4000) && wdProc.ExitCode == 0;
                if (!wdProc.HasExited) wdProc.Kill();
                Assert(wdExitedCleanly, "FM-06 real parent-kill crash recovery exited cleanly (code 0)");
            }

            // 3) Real watchdog-killed-before-main test: kill watchdog child while session is running, verify unexpected exit callback fires!
            using (var wdKillTest = new CursorRecoveryWatchdog())
            {
                var exitDetected = new ManualResetEventSlim(false);
                bool armed = wdKillTest.StartAndArm("tok-wdkill-03", new ScreenRect(100, 100, 500, 500), tok =>
                {
                    if (tok == "tok-wdkill-03") exitDetected.Set();
                });
                Assert(armed, "FM-06 watchdog-kill test armed");
                // Kill the child watchdog process directly to simulate watchdog crash
                foreach (var p in Process.GetProcessesByName(Path.GetFileNameWithoutExtension(exe!)))
                {
                    if (p.Id == Environment.ProcessId) continue;
                    try
                    {
                        if (p.StartTime >= DateTime.Now.AddSeconds(-10))
                        {
                            p.Kill();
                            break;
                        }
                    }
                    catch { }
                    finally { p.Dispose(); }
                }
                Assert(exitDetected.Wait(3000), "FM-06 main detected unexpected watchdog death");
            }

            Console.WriteLine("V15_SELF_CHECK_OK");
            return 0;
        }
        catch (Exception ex)
        {
            Console.Error.WriteLine($"V15_SELF_CHECK_FAILED: {ex.Message}");
            return 1;
        }
    }
}
