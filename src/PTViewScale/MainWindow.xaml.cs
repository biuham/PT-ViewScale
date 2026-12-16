using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Text.Json;
using System.Windows;
using System.Windows.Automation;
using System.Windows.Automation.Peers;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Interop;
using System.Windows.Markup;
using System.Windows.Media;
using System.Windows.Media.Animation;
using System.Windows.Threading;
using Microsoft.Win32;
using PTViewScale.UI;
using Drawing = System.Drawing;
using Forms = System.Windows.Forms;

namespace PTViewScale;

public partial class MainWindow : Window
{
    const int ToggleHotkey = 1, RestoreHotkey = 2;
    enum HotkeyTarget { None, Toggle, Restore, FrameHold, MiniMode, FocusMode, QuickCommand }
    enum DisplayNoticeKind { None, AutoRevertTimeout, AutoRestoreOnExit }
    enum ActiveSessionOwner { None, PlayTogether, Valorant, CustomBorderless, CustomDisplay }

    static readonly Brush DotMuted = Brush("#949CAD"), DotReady = Brush("#A8C5E5"),
        DotActive = Brush("#5EEAD4"), DotWarn = Brush("#F5B971"), DotError = Brush("#FDA4AF"),
        PrimaryBg = Brush("#F4F4F5"), PrimaryBorder = Brush("#F4F4F5"),
        ActiveBg = Brush("#1F2D3D"), ActiveBorder = Brush("#7594B7"),
        PresetBg = Brush("#101318"), PresetBorder = Brush("#303945"),
        PresetSelectedBg = Brush("#1F2D3D"), PresetSelectedBorder = Brush("#7594B7"),
        PresetSubMuted = Brush("#949CAD"), PresetSubSelected = Brush("#A8C5E5"),
        CardBorder = Brush("#303945"), ActiveCardBorder = Brush("#5EEAD4"),
        WarnCardBorder = Brush("#F5B971"), ErrorCardBorder = Brush("#FDA4AF"),
        PillActiveBg = Brush("#102A27"), PillActiveBorder = Brush("#2A6F68"), PillActiveText = Brush("#5EEAD4"),
        PillWarnBg = Brush("#1C150A"), PillWarnBorder = Brush("#F5B971"), PillWarnText = Brush("#FDE68A"),
        HotkeyRecordBg = Brush("#1E242E"), HotkeyRecordBorder = Brush("#A8C5E5"), HotkeyRecordText = Brush("#A8C5E5"),
        HotkeyWarnBorder = Brush("#F5B971"),
        SegActiveBg = Brush("#1F2D3D"), SegActiveBorder = Brush("#7594B7"), SegActiveText = Brush("#F4F4F5"),
        SegInactiveText = Brush("#949CAD");

    sealed record MonitorComboItem(DisplayModeSession.DisplayMonitorInfo Monitor, string Label)
    {
        public override string ToString() => Label;
    }

    sealed record ResComboItem(DisplayModeSession.ResolutionOption Option, string Label)
    {
        public override string ToString() => Label;
    }

    sealed record HzComboItem(int Hz, string Label)
    {
        public override string ToString() => Label;
    }

    readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(250) };
    readonly Drawing.Icon? appIcon;
    readonly Forms.NotifyIcon trayIcon;
    readonly Forms.ContextMenuStrip trayMenu;
    readonly Forms.ToolStripMenuItem trayShowItem, trayToggleItem, trayRestoreItem, trayProfilesItem, trayCheckUpdateItem, trayExportDiagItem, trayLogsItem, trayQuitItem;
    readonly RegisteredWaitHandle? showWaitHandle;
    readonly bool startInTray;
    nint hwnd;
    Process? viewportChild, displayChild;
    ActiveSessionOwner activeSessionOwner = ActiveSessionOwner.None;
    bool canToggle, canRestore, viewportBusy, displayBusy, viewportRestorePending, displayRestorePending;
    bool displayConfirmed, displayConfirmDialogOpen, valorantSeenRunning, closeAfterRestore, forceExit, allowClose, initializing = true, updatingCombos, trayRevealRequested;
    string? viewportError, displayError, displayNotice, displayNoticeTitle, appliedPtLabel, appliedValLabel, appliedValCompactLabel;
    string? savedValDeviceName, activeValDeviceName, hotkeyValidationWarning;
    int savedValWidth, savedValHeight, savedValHz, origValWidth, origValHeight, origValHz, tickCounter, valorantExitedTicks;
    int ptMonitorW = ViewportSession.DefaultWidth, ptMonitorH = 1440;
    HotkeyBinding toggleBinding = HotkeyBinding.DefaultToggle, restoreBinding = HotkeyBinding.DefaultRestore;
    HotkeyBinding frameHoldBinding = HotkeyBinding.DefaultFrameHold;
    bool frameHoldEnabled;
    (HotkeyBinding Toggle, HotkeyBinding Restore)? renderedBottomHotkeys;
    HotkeyFooterState? renderedHotkeyFooter;
    readonly FrameHoldSession frameHoldSession;
    HotkeyTarget recordingHotkey = HotkeyTarget.None;
    DisplayNoticeKind displayNoticeKind = DisplayNoticeKind.None;
    DisplayModeSession.DisplayScanResult? lastScan;
    Stopwatch? displayConfirmDeadline;
    List<ViewportSession.PtProfile> ptProfiles = [];
    List<ViewportSession.ValProfile> valProfiles = [];
    GpuInfo gpuInfo = new(GpuVendor.Unknown, "Unknown", false);
    List<CandidateWindow> customWindows = [];
    bool customDisplayMode, customProcessSeenRunning;
    bool animationsEnabled = true, ptTechPreviewMode, settingsOpen;
    readonly DispatcherTimer toastTimer = new() { Interval = TimeSpan.FromSeconds(2.6) };

    void ShowToast(string message)
    {
        if (!IsVisible) return;
        ToastText.Text = message;
        ToastBanner.Visibility = Visibility.Visible;
        toastTimer.Stop();
        toastTimer.Start();
    }

    void AboutLinkClick(object sender, RoutedEventArgs e)
    {
        if (sender is not Button { Tag: string url }) return;
        try { Process.Start(new ProcessStartInfo(url) { UseShellExecute = true }); }
        catch { ShowToast(Localization.T("Không thể mở liên kết", "Could not open link")); }
    }
    int settingsSectionIndex;
    string? savedCustomProcessName, activeCustomProcessName, appliedCustomLabel, customError, customNotice, customNoticeTitle, pendingReleaseUrl;
    UpdateCheckResult? pendingUpdate;
    bool updateInProgress;
    nint activeCustomHwnd;
    int customProcessExitedTicks;

    static SolidColorBrush Brush(string hex)
    {
        var brush = (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
        brush.Freeze();
        return brush;
    }

    static Drawing.Icon? LoadAppIcon()
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("PTViewScale.app.ico");
        if (stream != null) return new Drawing.Icon(stream);
        return Environment.ProcessPath is { } exe ? Drawing.Icon.ExtractAssociatedIcon(exe) : null;
    }

    [STAThread]
    public static int Main(string[] args)
    {
        Native.EnablePerMonitorV2();
        if (args.Length >= 1 && args[0] == ViewportSession.ChildArgument)
            return ViewportSession.RunChild(args.Length >= 2 ? args[1] : null);
        if (args is [DisplayModeSession.ChildArgument]) return DisplayModeSession.RunChild();
        if (args is [FrameHoldSession.ChildArgument, ..]) return FrameHoldSession.RunWatchdog(args[1..]);
        if (args is [FrameHoldSession.VerifyArgument, ..]) return FrameHoldSession.RunVerify(args[1..]);
        if (args is [MiniMode.MiniModeSession.WatchdogArgument]) return MiniMode.MiniModeSession.RunWatchdog();
        if (args is [FocusMode.CursorRecoveryWatchdog.WatchdogArgument]) return FocusMode.CursorRecoveryWatchdog.RunWatchdog();
        if (args is [UpdateService.ApplyArgument, ..]) return UpdateService.RunApplyUpdate(args[1..]);
        if (args is ["--update-self-check"]) return UpdateService.RunSelfCheck();
        if (args is ["--v14-self-check"]) return RunV14SelfCheck();
        if (args is ["--v15-self-check"]) return RunV15SelfCheck();
        if (args is ["--v16-self-check"]) return RunV16SelfCheck();
        UpdateService.ScheduleCleanupIfRequested(args);
        if (args is ["--preview-confirm"])
        {
            var previewApp = new Application { ShutdownMode = ShutdownMode.OnLastWindowClose };
            previewApp.Run(new UI.ObsidianConfirmDialog("2560×1440 @ 144 Hz  →  1600×1200 @ 200 Hz | True Stretched", vietnamese: true, timeoutSeconds: 15));
            return 0;
        }
        bool startInTray = args.Any(a => string.Equals(a, "--tray", StringComparison.OrdinalIgnoreCase));
        using var showEvent = new EventWaitHandle(false, EventResetMode.AutoReset, ViewportSession.ShowEventName);
        using var instance = new Mutex(true, ViewportSession.UiLock, out bool first);
        if (!first)
        {
            showEvent.Set();
            return 1;
        }
        AppDomain.CurrentDomain.UnhandledException += (_, e) =>
            AppLogger.Error("Unhandled domain exception", e.ExceptionObject as Exception);
        var app = new Application();
        app.DispatcherUnhandledException += (_, e) =>
            AppLogger.Error("Unhandled UI exception", e.Exception);
        try { return app.Run(new MainWindow(showEvent, startInTray)); }
        finally { instance.ReleaseMutex(); }
    }

    public MainWindow() : this(null) { }

    MainWindow(EventWaitHandle? showEvent, bool startInTray = false)
    {
        InitializeComponent();
        toastTimer.Tick += (_, _) => { toastTimer.Stop(); ToastBanner.Visibility = Visibility.Collapsed; };
        SizeChanged += (_, _) => UpdateResponsiveLayout();
        UpdateResponsiveLayout();
        HeaderVersionText.Text = $"v{AppLogger.AppVersion} · MIT License";
        (ptMonitorW, ptMonitorH) = ViewportSession.DetectMonitorSize();
        var defaultPreset = ViewportSession.ComputePreset(ptMonitorW, 64, 9);
        var saved = ViewportSession.LoadSettings(defaultPreset.Width, defaultPreset.Height);
        Localization.SetLanguage(saved.Language);
        (toggleBinding, restoreBinding) = HotkeyBinding.NormalizePair(saved.ToggleHotkey, saved.RestoreHotkey);
        frameHoldBinding = HotkeyBinding.NormalizeFrameHold(saved.FrameHoldHotkey, toggleBinding, restoreBinding);
        frameHoldEnabled = saved.FrameHoldEnabled;
        FrameHoldCardToggle.IsChecked = SettingsFrameHoldToggle.IsChecked = frameHoldEnabled;
        frameHoldSession = new FrameHoldSession();
        frameHoldSession.StatusChanged += (_, _) =>
        {
            if (frameHoldSession.IsHolding)
                ReleaseFocusModeForTransition("frame_hold_active");
            Dispatcher.BeginInvoke(RefreshFrameHoldStatus);
        };
        frameHoldSession.SetHotkey(frameHoldBinding);
        frameHoldSession.SetEnabled(frameHoldEnabled);
        WidthInput.Text = saved.Width.ToString();
        HeightInput.Text = saved.Height.ToString();
        MinimizeToTrayCheck.IsChecked = saved.MinimizeToTray;
        StartWithWindows.IsChecked = saved.StartWithWindows;
        ValAutoRestoreOnExit.IsChecked = saved.ValAutoRestoreOnExit ?? true;
        savedValWidth = saved.ValWidth;
        savedValHeight = saved.ValHeight;
        savedValHz = saved.ValHz;
        savedValDeviceName = saved.ValDeviceName;
        ptProfiles = saved.PtProfiles ?? [];
        valProfiles = saved.ValProfiles ?? [];
        savedCustomProcessName = saved.CustomGameProcess;
        customDisplayMode = string.Equals(saved.CustomGameMode, "display", StringComparison.OrdinalIgnoreCase);
        CustomWidthInput.Text = saved.CustomWidth.ToString();
        CustomHeightInput.Text = saved.CustomHeight.ToString();
        CustomAutoRestoreOnExit.IsChecked = saved.CustomAutoRestoreOnExit ?? true;
        initializing = false;
        ApplyPresetLabels(ptMonitorW, ptMonitorH);

        this.startInTray = startInTray && saved.MinimizeToTray;
        UI.WindowPlacementHelper.Restore(this);
        if (this.startInTray)
        {
            ShowInTaskbar = false;
            ShowActivated = false;
            WindowState = WindowState.Minimized;
            Opacity = 0;
            Loaded += OnLoadedStartInTray;
        }

        appIcon = LoadAppIcon();
        trayShowItem = new Forms.ToolStripMenuItem("Mở PT ViewScale", null, (_, _) => ShowFromTray())
        {
            Font = new Drawing.Font(Forms.Control.DefaultFont, Drawing.FontStyle.Bold)
        };
        trayToggleItem = new Forms.ToolStripMenuItem("Bật khung rộng", null, (_, _) => HandleToggleAction());
        trayRestoreItem = new Forms.ToolStripMenuItem("Khôi phục", null, (_, _) => HandleRestoreAll());
        trayProfilesItem = new Forms.ToolStripMenuItem("Preset nhanh");
        trayCheckUpdateItem = new Forms.ToolStripMenuItem("Kiểm tra cập nhật", null, (_, _) => _ = CheckForUpdatesAsync(fromTray: true));
        trayExportDiagItem = new Forms.ToolStripMenuItem("Xuất báo cáo chẩn đoán", null, (_, _) => ExportDiagnostics());
        trayLogsItem = new Forms.ToolStripMenuItem("Mở thư mục log", null, (_, _) => AppLogger.OpenLogFolder());
        trayQuitItem = new Forms.ToolStripMenuItem("Thoát hẳn (Quit)", null, (_, _) => QuitApplication());
        trayMenu = new Forms.ContextMenuStrip();
        trayMenu.Items.AddRange([
            trayShowItem,
            new Forms.ToolStripSeparator(),
            trayToggleItem,
            trayRestoreItem,
            trayProfilesItem,
            new Forms.ToolStripSeparator(),
            trayCheckUpdateItem,
            trayExportDiagItem,
            trayLogsItem,
            trayQuitItem
        ]);
        trayIcon = new Forms.NotifyIcon
        {
            Icon = appIcon,
            Text = "PT ViewScale",
            ContextMenuStrip = trayMenu,
            Visible = true
        };
        trayIcon.MouseClick += (_, e) => { if (e.Button == Forms.MouseButtons.Left) ShowFromTray(); };

        if (showEvent != null)
            showWaitHandle = ThreadPool.RegisterWaitForSingleObject(showEvent, (_, _) => Dispatcher.BeginInvoke(ShowFromTray), null, -1, false);

        UpdateCustomModeButtons();
        InitializeV14(saved);
        InitializeV15(saved);
        InitializeV16(saved);
        ApplyLanguage(refreshDisplayCombos: false);
        timer.Tick += (_, _) => OnTimerTick();
    }

    void UpdateResponsiveLayout()
    {
        bool narrow = ActualWidth > 0 && ActualWidth < 720;

        foreach (var (grid, preview) in new (Grid, FrameworkElement)[] { (PtLayout, PtLargePreview), (ValLayout, ValLargePreview), (CustomLayout, CustomLargePreview) })
        {
            grid.ColumnDefinitions[0].Width = new GridLength(narrow ? 1 : 42, GridUnitType.Star);
            grid.ColumnDefinitions[1].Width = new GridLength(narrow ? 0 : 58, GridUnitType.Star);
            Grid.SetColumn(preview, narrow ? 0 : 1);
            Grid.SetRow(preview, narrow ? 1 : 0);
            preview.Margin = new Thickness(narrow ? 0 : 16, 0, 0, 10);
        }

        bool threeCol = ActualWidth >= 1160;
        bool singleCol = ActualWidth > 0 && ActualWidth < 860;
        if (threeCol)
        {
            PtUtilityRow.ColumnDefinitions[0].Width = new GridLength(28, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[1].Width = new GridLength(10, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[2].Width = new GridLength(30, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[3].Width = new GridLength(10, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[4].Width = new GridLength(42, GridUnitType.Star);
            Grid.SetColumn(FrameHoldCard, 0); Grid.SetRow(FrameHoldCard, 0); Grid.SetColumnSpan(FrameHoldCard, 1);
            Grid.SetColumn(FocusModeCard, 2); Grid.SetRow(FocusModeCard, 0); Grid.SetColumnSpan(FocusModeCard, 1);
            Grid.SetColumn(MiniModeCard, 4); Grid.SetRow(MiniModeCard, 0); Grid.SetColumnSpan(MiniModeCard, 1);
            FocusModeCard.Margin = new Thickness(0);
            MiniModeCard.Margin = new Thickness(0);
        }
        else if (!singleCol)
        {
            PtUtilityRow.ColumnDefinitions[0].Width = new GridLength(50, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[1].Width = new GridLength(10, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[2].Width = new GridLength(50, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[3].Width = new GridLength(0, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[4].Width = new GridLength(0, GridUnitType.Star);
            Grid.SetColumn(FrameHoldCard, 0); Grid.SetRow(FrameHoldCard, 0); Grid.SetColumnSpan(FrameHoldCard, 1);
            Grid.SetColumn(FocusModeCard, 2); Grid.SetRow(FocusModeCard, 0); Grid.SetColumnSpan(FocusModeCard, 3);
            Grid.SetColumn(MiniModeCard, 0); Grid.SetRow(MiniModeCard, 1); Grid.SetColumnSpan(MiniModeCard, 5);
            FocusModeCard.Margin = new Thickness(0);
            MiniModeCard.Margin = new Thickness(0, 10, 0, 0);
        }
        else
        {
            PtUtilityRow.ColumnDefinitions[0].Width = new GridLength(1, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[1].Width = new GridLength(0, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[2].Width = new GridLength(0, GridUnitType.Star);
            PtUtilityRow.ColumnDefinitions[3].Width = new GridLength(0, GridUnitType.Pixel);
            PtUtilityRow.ColumnDefinitions[4].Width = new GridLength(0, GridUnitType.Star);
            Grid.SetColumn(FrameHoldCard, 0); Grid.SetRow(FrameHoldCard, 0); Grid.SetColumnSpan(FrameHoldCard, 1);
            Grid.SetColumn(FocusModeCard, 0); Grid.SetRow(FocusModeCard, 1); Grid.SetColumnSpan(FocusModeCard, 1);
            Grid.SetColumn(MiniModeCard, 0); Grid.SetRow(MiniModeCard, 2); Grid.SetColumnSpan(MiniModeCard, 1);
            FocusModeCard.Margin = new Thickness(0, 10, 0, 0);
            MiniModeCard.Margin = new Thickness(0, 10, 0, 0);
        }
    }

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        hwnd = new WindowInteropHelper(this).Handle;
        UI.WindowPlacementHelper.ApplyDarkTitleBar(this);
        HwndSource.FromHwnd(hwnd).AddHook(OnMessage);
        canRestore = Native.RegisterHotKey(hwnd, RestoreHotkey, restoreBinding.RegisterModifiers, restoreBinding.VirtualKey);
        canToggle = Native.RegisterHotKey(hwnd, ToggleHotkey, toggleBinding.RegisterModifiers, toggleBinding.VirtualKey);
        RegisterMiniModeHotkeyOnInit();
        RegisterFocusModeHotkeyOnInit();
        RegisterQuickCommandHotkeyOnInit();
        AppLogger.Info($"Started PT ViewScale v{AppLogger.AppVersion} (lang={Localization.CurrentLanguage}, toggle={toggleBinding.CanonicalText}, restore={restoreBinding.CanonicalText}, startInTray={startInTray})");
        if (!canRestore) AppLogger.Warn($"RegisterHotKey failed for restore shortcut {restoreBinding.CanonicalText}");
        if (!canToggle) AppLogger.Warn($"RegisterHotKey failed for toggle shortcut {toggleBinding.CanonicalText}");
        Refresh(pollTargetWindow: !startInTray);
    }

    bool gpuDetected;
    bool customWindowsScanned;

    void EnsureDisplayAndGpuScanned()
    {
        if (!gpuDetected)
        {
            gpuDetected = true;
            gpuInfo = GpuDiagnostics.DetectPrimaryGpu();
            UpdateGpuUi();
        }
        if (lastScan == null)
            ScanDisplay(applySavedSelection: true);
    }

    void EnsureCustomWindowsScanned()
    {
        if (customWindowsScanned) return;
        customWindowsScanned = true;
        ScanCustomWindows(applySavedSelection: true);
    }

    void LanguageToggleClick(object sender, RoutedEventArgs e)
    {
        Localization.SetLanguage(Localization.IsEnglish ? Localization.DefaultLanguage : Localization.EnglishLanguage);
        SaveCurrentSettings();
        ApplyLanguage(refreshDisplayCombos: true);
    }

    void SettingsToggleClick(object sender, RoutedEventArgs e) => SetSettingsOpen(!settingsOpen);
    void SettingsBackClick(object sender, RoutedEventArgs e) => SetSettingsOpen(false);

    void SetSettingsOpen(bool open)
    {
        settingsOpen = open;
        MainWorkspacePanel.Visibility = open ? Visibility.Collapsed : Visibility.Visible;
        SettingsViewPanel.Visibility = open ? Visibility.Visible : Visibility.Collapsed;
        UpdateSettingsFooter();
        SettingsButton.Background = open ? SegActiveBg : Brush("#1E242E");
        SettingsButton.BorderBrush = open ? SegActiveBorder : Brush("#303945");
        FadeIn(open ? SettingsViewPanel : MainWorkspacePanel);
        if (open) SelectSettingsSection(settingsSectionIndex);
    }

    void SettingsEmergencyRestoreClick(object sender, RoutedEventArgs e) => HandleRestoreAll();

    void UpdateSettingsFooter()
    {
        bool active = viewportChild != null || displayChild != null;
        GameActionBar.Visibility = settingsOpen ? Visibility.Collapsed : Visibility.Visible;
        SettingsFooter.Visibility = settingsOpen ? Visibility.Visible : Visibility.Collapsed;
        SettingsEmergencyRestore.Visibility = active ? Visibility.Visible : Visibility.Collapsed;
        SettingsEmergencyRestore.Content = Localization.T("Khôi phục ngay", "Restore now");
        SettingsFooterStatus.Text = active ? Localization.T("Phiên đang hoạt động", "Session active") : "PT ViewScale · Obsidian Edition";
    }

    void SettingsNavClick(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && int.TryParse(btn.Tag?.ToString(), out int idx))
            SelectSettingsSection(idx);
    }

    void SelectSettingsSection(int index)
    {
        settingsSectionIndex = Math.Clamp(index, 0, 4);
        var sections = new Border[]
        {
            SettingsSectionGeneral,
            SettingsSectionHotkeys,
            SettingsSectionUpdates,
            SettingsSectionDiag,
            SettingsSectionAbout
        };
        var navButtons = new Button[]
        {
            SettingsNavGeneralBtn,
            SettingsNavHotkeysBtn,
            SettingsNavUpdatesBtn,
            SettingsNavDiagBtn,
            SettingsNavAboutBtn
        };
        for (int i = 0; i < sections.Length; i++)
        {
            bool active = i == settingsSectionIndex;
            sections[i].Visibility = active ? Visibility.Visible : Visibility.Collapsed;
            navButtons[i].Background = active ? SegActiveBg : Brushes.Transparent;
            navButtons[i].BorderBrush = active ? SegActiveBorder : Brushes.Transparent;
        }
        if (settingsSectionIndex == 3)
        {
            EnsureDisplayAndGpuScanned();
            RefreshDiagnosticsOverview();
        }
        FadeIn(sections[settingsSectionIndex]);
        UtilityStatusButton.Visibility = settingsSectionIndex == 2 && !string.IsNullOrEmpty(UtilityStatusText.Text)
            ? Visibility.Visible
            : Visibility.Collapsed;
    }

    void FadeIn(UIElement element)
    {
        element.BeginAnimation(OpacityProperty, animationsEnabled
            ? new DoubleAnimation(0.65, 1, TimeSpan.FromMilliseconds(150)) { EasingFunction = new QuadraticEase { EasingMode = EasingMode.EaseOut } }
            : null);
    }

    void SettingsLangViClick(object sender, RoutedEventArgs e)
    {
        if (!Localization.IsEnglish) return;
        Localization.SetLanguage(Localization.DefaultLanguage);
        SaveCurrentSettings();
        ApplyLanguage(refreshDisplayCombos: true);
    }

    void SettingsLangEnClick(object sender, RoutedEventArgs e)
    {
        if (Localization.IsEnglish) return;
        Localization.SetLanguage(Localization.EnglishLanguage);
        SaveCurrentSettings();
        ApplyLanguage(refreshDisplayCombos: true);
    }

    void OpenLogsClick(object sender, RoutedEventArgs e) => AppLogger.OpenLogFolder();

    void AnimationOptionChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        animationsEnabled = AnimationToggleCheck.IsChecked == true;
    }

    void PtPreviewVisualClick(object sender, RoutedEventArgs e) => SetPtPreviewMode(technical: false);
    void PtPreviewTechClick(object sender, RoutedEventArgs e) => SetPtPreviewMode(technical: true);

    void SetPtPreviewMode(bool technical)
    {
        ptTechPreviewMode = technical;
        PtVisualStage.Visibility = technical ? Visibility.Collapsed : Visibility.Visible;
        PtTechStage.Visibility = technical ? Visibility.Visible : Visibility.Collapsed;
        PtPreviewVisualBtn.Background = !technical ? SegActiveBg : Brushes.Transparent;
        PtPreviewVisualBtn.BorderBrush = !technical ? SegActiveBorder : Brushes.Transparent;
        PtPreviewVisualBtn.Foreground = !technical ? SegActiveText : SegInactiveText;
        PtPreviewTechBtn.Background = technical ? SegActiveBg : Brushes.Transparent;
        PtPreviewTechBtn.BorderBrush = technical ? SegActiveBorder : Brushes.Transparent;
        PtPreviewTechBtn.Foreground = technical ? SegActiveText : SegInactiveText;
        UpdateSizePreview();
    }

    void ApplyLanguage(bool refreshDisplayCombos)
    {
        PtWidthLabel.Text = Localization.T("Chiều rộng (px)", "Width (px)");
        PtHeightLabel.Text = Localization.T("Chiều cao (px)", "Height (px)");
        Language = XmlLanguage.GetLanguage(Localization.IsEnglish ? "en-US" : "vi-VN");
        bool en = Localization.IsEnglish;
        AutomationProperties.SetName(LanguageToggleButton, en ? "EN" : "VI");
        LanguageToggleButton.ToolTip = Localization.T("Chuyển sang English", "Switch to Tiếng Việt");
        LangViPill.Background = !en ? SegActiveBg : Brushes.Transparent;
        LangViPill.BorderBrush = !en ? SegActiveBorder : Brushes.Transparent;
        LangViText.Foreground = !en ? SegActiveText : SegInactiveText;
        LangEnPill.Background = en ? SegActiveBg : Brushes.Transparent;
        LangEnPill.BorderBrush = en ? SegActiveBorder : Brushes.Transparent;
        LangEnText.Foreground = en ? SegActiveText : SegInactiveText;
        HeaderSubtitle.Text = "Your screen. Your rules.  |  視野を広げる。";
        SettingsButton.ToolTip = Localization.Obsidian.SettingsTooltip;
        SettingsButtonText.Text = Localization.Obsidian.SettingsTooltip;

        PtCardTitleText.Text = Localization.T("Tùy chỉnh khung hình", "Customize viewport");
        PtCardSubtitleText.Text = Localization.T("Giữ nguyên độ phân giải màn hình.", "Keep your display resolution unchanged.");
        PtTargetHeader.Text = Localization.T("KHUNG MỤC TIÊU (RỘNG × CAO)", "TARGET FRAME (WIDTH × HEIGHT)");
        AutomationProperties.SetName(WidthInput, Localization.T("Chiều rộng", "Width"));
        AutomationProperties.SetName(HeightInput, Localization.T("Chiều cao", "Height"));
        PtPreviewHeader.Text = Localization.Obsidian.PreviewHeader;
        PtPreviewSubtitle.Text = Localization.Obsidian.PreviewSubtitle;
        PtPreviewModeTag.Text = Localization.T("KHUNG HÌNH KHÔNG VIỀN", "BORDERLESS VIEWPORT");
        PtPreviewVisualBtn.Content = Localization.Obsidian.PreviewVisual;
        PtPreviewTechBtn.Content = Localization.Obsidian.PreviewTechnical;
        PtTechMonitorLabel.Text = Localization.Obsidian.TechMonitorLabel;
        PtTechTargetLabel.Text = Localization.Obsidian.TechTargetLabel;
        PtTechOffsetLabel.Text = Localization.Obsidian.TechOffsetLabel;
        PtTechFovLabel.Text = Localization.Obsidian.TechFovLabel;
        PtTechApiLabel.Text = Localization.Obsidian.TechApiLabel;
        PtMetricResLabel.Text = Localization.T("KHUNG MỤC TIÊU", "TARGET FRAME");
        PtMetricAspectLabel.Text = Localization.T("CHIỀU CAO", "HEIGHT");
        PtMetricModeLabel.Text = Localization.Obsidian.MetricMode;
        PtMetricModeVal.Text = Localization.Obsidian.MetricModeBorderless;
        RestoreButton.Content = Localization.T("_Khôi phục", "_Restore");

        ValCardTitleText.Text = Localization.Obsidian.ValCardTitle;
        ValCardSubtitleText.Text = Localization.Obsidian.ValCardSubtitle;
        ValGpuReadyPillText.Text = Localization.Obsidian.ValGpuReadyPill;
        ValMonitorHeader.Text = Localization.T("MÀN HÌNH ĐANG DÙNG", "ACTIVE DISPLAY");
        ScanDisplayButton.Content = Localization.T("Quét màn hình", "Scan displays");
        AutomationProperties.SetName(ValMonitorCombo, Localization.T("Chọn màn hình", "Select display"));
        ValResHeader.Text = Localization.T("Độ phân giải (4:3 / 5:4)", "Resolution (4:3 / 5:4)");
        AutomationProperties.SetName(ValResCombo, Localization.T("Độ phân giải", "Resolution"));
        ValHzHeader.Text = Localization.T("Tần số quét", "Refresh rate");
        AutomationProperties.SetName(ValHzCombo, Localization.T("Tần số quét", "Refresh rate"));
        ValCompareOrigPrefix.Text = Localization.T("Gốc: ", "Original: ");
        ValCompareTargetPrefix.Text = Localization.T("Mục tiêu: ", "Target: ");
        ValAutoRestoreOnExit.Content = Localization.T("Tự khôi phục màn hình gốc khi thoát Valorant", "Auto-restore original display when Valorant exits");
        ValConfirmButton.Content = Localization.T("Giữ cấu hình", "Keep changes");
        ValRevertButton.Content = Localization.T("Hoàn tác ngay", "Revert now");
        ValApplyButton.Content = Localization.Obsidian.BottomApply;
        ValRestoreButton.Content = Localization.Obsidian.BottomRestore;
        ValGuideHeader.Text = Localization.GpuScaling.Header;
        ValGpuHonestNotice.Text = Localization.T(
            "Cần bật Full Panel trong trình điều khiển; chưa xác minh tự động.",
            "Requires Full Panel / Full-screen scaling in GPU driver; not auto-verified.");
        ValGuideStep1.Text = Localization.T(
            "1. Chọn độ phân giải (4:3 / 5:4) + Hz cao nhất → bấm Áp dụng và xác nhận trong 15 giây.",
            "1. Pick a 4:3 / 5:4 resolution + highest Hz → click Apply and confirm within 15 seconds.");
        ValGuideStep2.Text = Localization.T(
            "2. Nếu còn viền đen 2 bên: bật Full Panel / Full-screen scaling trong AMD Software / NVIDIA Control Panel.",
            "2. If black bars remain: enable Full Panel / Full-screen scaling in AMD Software / NVIDIA Control Panel.");
        ValGuideStep3.Text = Localization.T(
            "3. Mở Valorant → kiểm tra trong Practice Range xem cảnh 3D và nhân vật có giãn ngang thật không.",
            "3. Launch Valorant → verify in Practice Range that 3D world geometry and models stretch horizontally.");
        ValPreviewHeader.Text = Localization.Obsidian.ValPreviewHeader;
        ValStage1Title.Text = Localization.Obsidian.ValStageNative;
        ValStage2Title.Text = Localization.Obsidian.ValStageTarget;
        ValStage3Title.Text = Localization.Obsidian.ValStageStretched;
        ValStage3Sub.Text = Localization.Obsidian.ValStageStretchedSub;
        ValMetricWinLabel.Text = Localization.Obsidian.ValMetricWinLabel;
        ValMetricGpuLabel.Text = Localization.Obsidian.ValMetricGpuLabel;
        ValMetricGpuVal.Text = Localization.Obsidian.ValMetricGpuValue;
        ValMetricSafetyLabel.Text = Localization.Obsidian.ValMetricSafetyLabel;
        ValMetricSafetyVal.Text = Localization.Obsidian.ValMetricSafetyValue;

        CustomCardTitleText.Text = Localization.Obsidian.CustomCardTitle;
        CustomCardSubtitleText.Text = Localization.Obsidian.CustomCardSubtitle;

        SettingsBackLabel.Text = Localization.T("Quay lại", "Back");
        AutomationProperties.SetName(SettingsBackButton, SettingsBackLabel.Text);
        SettingsTitleText.Text = Localization.Obsidian.SettingsTitle;
        SettingsNavGeneralTitle.Text = Localization.Obsidian.SettingsNavGeneralTitle;
        SettingsNavGeneralSub.Text = Localization.Obsidian.SettingsNavGeneralSub;
        SettingsNavHotkeysTitle.Text = Localization.Obsidian.SettingsNavHotkeysTitle;
        SettingsNavHotkeysSub.Text = Localization.Obsidian.SettingsNavHotkeysSub;
        SettingsNavUpdatesTitle.Text = Localization.Obsidian.SettingsNavUpdatesTitle;
        SettingsNavUpdatesSub.Text = Localization.Obsidian.SettingsNavUpdatesSub;
        SettingsNavDiagTitle.Text = Localization.Obsidian.SettingsNavDiagTitle;
        SettingsNavDiagSub.Text = Localization.Obsidian.SettingsNavDiagSub;
        SettingsNavAboutTitle.Text = Localization.Obsidian.SettingsNavAboutTitle;
        SettingsNavAboutSub.Text = Localization.Obsidian.SettingsNavAboutSub;

        SettingsGeneralHeader.Text = Localization.Obsidian.SettingsGeneralHeader;
        SettingsStartupSectionLabel.Text = Localization.T("KHỞI ĐỘNG & HOẠT ĐỘNG", "STARTUP & BEHAVIOR");
        SettingsAppearanceSectionLabel.Text = Localization.T("GIAO DIỆN", "APPEARANCE");
        SettingsTrayLabel.Text = Localization.T("Chạy ngầm dưới khay hệ thống khi bấm X", "Minimize to system tray on close");
        SettingsTrayHint.Text = Localization.Obsidian.SettingsTrayHint;
        MinimizeToTrayCheck.Content = SettingsTrayLabel.Text;
        SettingsStartupLabel.Text = Localization.T("Khởi động cùng Windows", "Start with Windows");
        SettingsStartupHint.Text = Localization.Obsidian.SettingsStartupHint;
        StartWithWindows.Content = SettingsStartupLabel.Text;
        SettingsAnimLabel.Text = Localization.Obsidian.AnimationsToggle;
        SettingsAnimHint.Text = Localization.Obsidian.SettingsAnimHint;
        AnimationToggleCheck.Content = SettingsAnimLabel.Text;
        SettingsLanguageLabel.Text = Localization.Obsidian.SettingsLanguageLabel;
        SettingsLanguageHint.Text = Localization.Obsidian.SettingsLanguageHint;
        SettingsLangViBtn.Background = !en ? SegActiveBg : Brushes.Transparent;
        SettingsLangViBtn.BorderBrush = !en ? SegActiveBorder : Brushes.Transparent;
        SettingsLangViBtn.Foreground = !en ? SegActiveText : SegInactiveText;
        SettingsLangEnBtn.Background = en ? SegActiveBg : Brushes.Transparent;
        SettingsLangEnBtn.BorderBrush = en ? SegActiveBorder : Brushes.Transparent;
        SettingsLangEnBtn.Foreground = en ? SegActiveText : SegInactiveText;

        SettingsHotkeysHeader.Text = Localization.Obsidian.SettingsHotkeysHeader;
        FooterToggleLabel.Text = Localization.T("Bật/Tắt theo tab", "Toggle active tab");
        FooterRestoreLabel.Text = Localization.T("Khôi phục ngay", "Restore now");
        HotkeyToggleHint.Text = Localization.T("Bật hoặc tắt chế độ của tab hiện tại", "Toggle the current tab's mode");
        HotkeyRestoreHint.Text = Localization.T("Khôi phục màn hình khẩn cấp", "Restore the display in an emergency");
        ValCompareHeader.Text = Localization.T("HIỆN TẠI → MỤC TIÊU", "CURRENT → TARGET");
        SettingsUpdatesHeader.Text = Localization.Obsidian.SettingsUpdatesHeader;
        SettingsCurrentVersionLabel.Text = Localization.Obsidian.SettingsCurrentVersionLabel;
        SettingsUpdatesVersionVal.Text = $"v{AppLogger.AppVersion} · Obsidian Edition";
        SettingsUpdatesDesc.Text = Localization.Obsidian.SettingsUpdatesDesc;
        SettingsDiagHeader.Text = Localization.Obsidian.SettingsDiagHeader;
        SettingsDiagDesc.Text = Localization.Obsidian.SettingsDiagDesc;
        SettingsDiagSysTitle.Text = Localization.Diagnostics.ExportButton;
        SettingsDiagSysHint.Text = Localization.T("Lưu thông số màn hình, GPU và trạng thái hỗ trợ lỗi.", "Save system and application info for support.");
        SettingsDiagLogsTitle.Text = Localization.Obsidian.OpenLogsButton;
        SettingsDiagLogsHint.Text = Localization.T("Mở thư mục chứa tệp log cục bộ trong File Explorer.", "Open the application log directory.");
        AutomationProperties.SetName(OpenLogsButton, Localization.Obsidian.OpenLogsButton);
        SettingsAboutHeader.Text = Localization.Obsidian.SettingsAboutHeader;
        AboutReportButton.Content = Localization.T("Báo lỗi ↗", "Report Issue ↗");
        SettingsAboutVersionText.Text = $"Version {AppLogger.AppVersion} · Open Source · MIT License";
        SettingsAboutSafetyText.Text = Localization.T("Không can thiệp bộ nhớ hoặc chỉnh sửa tệp game.", "No game memory or game files are modified.");

        trayShowItem.Text = Localization.T("Mở PT ViewScale", "Open PT ViewScale");
        trayProfilesItem.Text = Localization.Profiles.TrayMenuHeader;
        trayCheckUpdateItem.Text = Localization.Updates.CheckButton;
        trayExportDiagItem.Text = Localization.Diagnostics.ExportButton;
        trayLogsItem.Text = Localization.T("Mở thư mục log", "Open logs");
        trayQuitItem.Text = Localization.T("Thoát hẳn (Quit)", "Quit");

        ApplyLanguageV11();
        FrameHoldSubtitle.Text = Localization.T(
            "Giữ và tiếp tục khung hình khi game ở chế độ cửa sổ.",
            "Hold and resume the frame while the game is in windowed mode.");
        ApplyLanguageV15();
        ApplyLanguageV16();

        if (refreshDisplayCombos)
        {
            if (lastScan is { Ok: true, Monitors.Length: > 0 })
            {
                RebuildDisplayComboLabels();
                RebuildCustomDisplayComboLabels();
            }
            else if (lastScan is { Ok: false })
            {
                ValMonitorInfo.Text = Localization.T("Không đọc được thông tin màn hình", "Unable to read display info");
                CustomMonitorInfo.Text = ValMonitorInfo.Text;
            }
        }

        UpdateSizePreview();
        Refresh(pollTargetWindow: true);
    }

    void EditToggleHotkeyClick(object sender, RoutedEventArgs e) => ToggleHotkeyRecording(HotkeyTarget.Toggle, EditToggleHotkeyButton);
    void EditRestoreHotkeyClick(object sender, RoutedEventArgs e) => ToggleHotkeyRecording(HotkeyTarget.Restore, EditRestoreHotkeyButton);
    void EditFrameHoldHotkeyClick(object sender, RoutedEventArgs e) => ToggleHotkeyRecording(HotkeyTarget.FrameHold, EditFrameHoldHotkeyButton);

    void FrameHoldEnabledChanged(object sender, RoutedEventArgs e)
    {
        if (initializing || ((CheckBox)sender).IsChecked == frameHoldEnabled) return;
        frameHoldEnabled = ((CheckBox)sender).IsChecked == true;
        FrameHoldCardToggle.IsChecked = SettingsFrameHoldToggle.IsChecked = frameHoldEnabled;
        frameHoldSession.SetEnabled(frameHoldEnabled);
        SaveCurrentSettings();
        RefreshFrameHoldStatus();
    }

    void ResetFrameHoldHotkeyClick(object sender, RoutedEventArgs e) => SaveFrameHoldHotkey(HotkeyBinding.DefaultFrameHold);

    void SaveFrameHoldHotkey(HotkeyBinding candidate)
    {
        recordingHotkey = HotkeyTarget.None;
        if (candidate == toggleBinding || candidate == restoreBinding || candidate == miniModeBinding || candidate == focusModeBinding)
        {
            string otherName = candidate == toggleBinding ? FooterToggleLabel.Text
                : candidate == restoreBinding ? FooterRestoreLabel.Text
                : candidate == miniModeBinding ? SettingsMiniModeKeyLabel.Text
                : SettingsFocusModeKeyLabel.Text;
            ShowHotkeyConflict(candidate, otherName);
            return;
        }
        hotkeyValidationWarning = null;
        frameHoldSession.SetHotkey(candidate);
        frameHoldBinding = candidate;
        SaveCurrentSettings();
        ShowToast(Localization.T("Đã lưu phím tắt", "Shortcut saved"));
        Refresh();
    }

    void ShowHotkeyConflict(HotkeyBinding candidate, string otherName)
    {
        hotkeyValidationWarning = Localization.T(
            $"Phím tắt {candidate.CanonicalText} đang trùng với {otherName}.",
            $"Shortcut {candidate.CanonicalText} is already used by {otherName}.");
        recordingHotkey = HotkeyTarget.None;
        RefreshHotkeyFooter();
    }

    void ToggleHotkeyRecording(HotkeyTarget target, Button button)
    {
        if (recordingHotkey == target)
        {
            CancelHotkeyRecording();
            return;
        }
        recordingHotkey = target;
        hotkeyValidationWarning = null;
        RefreshHotkeyFooter();
        button.Focus();
    }

    void CancelHotkeyRecording()
    {
        if (recordingHotkey == HotkeyTarget.None) return;
        recordingHotkey = HotkeyTarget.None;
        hotkeyValidationWarning = null;
        RefreshHotkeyFooter();
    }

    void HotkeyButtonLostFocus(object sender, KeyboardFocusChangedEventArgs e)
    {
        if (recordingHotkey != HotkeyTarget.None)
            CancelHotkeyRecording();
    }

    void WindowDeactivated(object? sender, EventArgs e)
    {
        if (recordingHotkey != HotkeyTarget.None)
            CancelHotkeyRecording();
    }

    void WindowPreviewKeyDown(object sender, KeyEventArgs e)
    {
        if (recordingHotkey == HotkeyTarget.None) return;
        e.Handled = true;

        Key actualKey = e.Key == Key.System ? e.SystemKey : e.Key;
        if (actualKey == Key.Escape)
        {
            CancelHotkeyRecording();
            return;
        }
        if (HotkeyBinding.IsModifierKey(actualKey)) return;

        if (recordingHotkey == HotkeyTarget.FrameHold)
        {
            if (e.IsRepeat) return;
            if (HotkeyBinding.TryFromWpfKey(actualKey, Keyboard.Modifiers, out var frameHoldCandidate, allowSingleKey: true))
                SaveFrameHoldHotkey(frameHoldCandidate);
            else
            {
                hotkeyValidationWarning = Localization.T(
                    "Dùng phím `, A–Z, 0–9 hoặc F1–F12, có thể kèm Ctrl / Alt / Shift (Esc để hủy).",
                    "Use `, A–Z, 0–9, or F1–F12, with optional Ctrl / Alt / Shift (Esc to cancel).");
                RefreshHotkeyFooter();
            }
            return;
        }

        if (!HotkeyBinding.TryFromWpfKey(actualKey, Keyboard.Modifiers, out var candidate))
        {
            hotkeyValidationWarning = Localization.T(
                "Cần tổ hợp Ctrl / Alt / Shift + phím A–Z, 0–9 hoặc F1–F12 (Esc để hủy).",
                "Use Ctrl / Alt / Shift + A–Z, 0–9, or F1–F12 (Esc to cancel).");
            RefreshHotkeyFooter();
            return;
        }

        if (recordingHotkey == HotkeyTarget.MiniMode)
        {
            SaveMiniModeHotkey(candidate);
            return;
        }

        if (recordingHotkey == HotkeyTarget.FocusMode)
        {
            SaveFocusModeHotkey(candidate);
            return;
        }

        if (recordingHotkey == HotkeyTarget.QuickCommand)
        {
            SaveQuickCommandHotkey(candidate);
            return;
        }

        var other = recordingHotkey == HotkeyTarget.Toggle ? restoreBinding : toggleBinding;
        if (candidate == other || candidate == frameHoldBinding || candidate == miniModeBinding || candidate == focusModeBinding || candidate == quickCommandBinding)
        {
            string otherName = candidate == frameHoldBinding ? SettingsFrameHoldKeyLabel.Text
                : candidate == miniModeBinding ? SettingsMiniModeKeyLabel.Text
                : candidate == focusModeBinding ? SettingsFocusModeKeyLabel.Text
                : candidate == quickCommandBinding ? SettingsQuickCommandKeyLabel.Text
                : recordingHotkey == HotkeyTarget.Toggle ? FooterRestoreLabel.Text : FooterToggleLabel.Text;
            ShowHotkeyConflict(candidate, otherName);
            return;
        }

        int id = recordingHotkey == HotkeyTarget.Toggle ? ToggleHotkey : RestoreHotkey;
        bool wasRegistered = recordingHotkey == HotkeyTarget.Toggle ? canToggle : canRestore;
        if (hwnd != 0 && wasRegistered)
            Native.UnregisterHotKey(hwnd, id);

        bool registered = hwnd == 0 || Native.RegisterHotKey(hwnd, id, candidate.RegisterModifiers, candidate.VirtualKey);
        if (recordingHotkey == HotkeyTarget.Toggle)
        {
            toggleBinding = candidate;
            canToggle = registered;
        }
        else
        {
            restoreBinding = candidate;
            canRestore = registered;
        }

        recordingHotkey = HotkeyTarget.None;
        hotkeyValidationWarning = null;
        if (registered)
            AppLogger.Info($"Updated {(id == ToggleHotkey ? "toggle" : "restore")} shortcut to {candidate.CanonicalText}");
        else
            AppLogger.Warn($"RegisterHotKey failed for updated {(id == ToggleHotkey ? "toggle" : "restore")} shortcut {candidate.CanonicalText}");
        SaveCurrentSettings();
        ShowToast(registered ? Localization.T("Đã lưu phím tắt", "Shortcut saved") : Localization.T("Không thể đăng ký phím tắt", "Could not register shortcut"));
        Refresh();
    }

    void OnLoadedStartInTray(object sender, RoutedEventArgs e)
    {
        Loaded -= OnLoadedStartInTray;
        if (!trayRevealRequested) HideToTray();
        else ShowInTaskbar = true;
        WindowState = WindowState.Normal;
        Opacity = 1;
        ShowActivated = true;
    }

    nint OnMessage(nint window, int message, nint wParam, nint lParam, ref bool handled)
    {
        if (message == WmDisplayChange)
        {
            Dispatcher.BeginInvoke(HandleDisplayTopologyChanged);
            return 0;
        }
        if (message != Native.WmHotkey || wParam != ToggleHotkey && wParam != RestoreHotkey && wParam != MiniModeHotkey && wParam != FocusModeHotkey && wParam != QuickCommandHotkey) return 0;
        handled = true;
        if (recordingHotkey != HotkeyTarget.None)
        {
            if (wParam == MiniModeHotkey)
            {
                if (recordingHotkey == HotkeyTarget.MiniMode) CancelHotkeyRecording();
                else ShowHotkeyConflict(miniModeBinding, SettingsMiniModeKeyLabel.Text);
                return 0;
            }
            if (wParam == FocusModeHotkey)
            {
                if (recordingHotkey == HotkeyTarget.FocusMode) CancelHotkeyRecording();
                else ShowHotkeyConflict(focusModeBinding, SettingsFocusModeKeyLabel.Text);
                return 0;
            }
            if (wParam == QuickCommandHotkey)
            {
                if (recordingHotkey == HotkeyTarget.QuickCommand) CancelHotkeyRecording();
                else ShowHotkeyConflict(quickCommandBinding, SettingsQuickCommandKeyLabel.Text);
                return 0;
            }
            bool isRestore = wParam == RestoreHotkey;
            if (isRestore) HandleRestoreAll();
            if (recordingHotkey == (isRestore ? HotkeyTarget.Restore : HotkeyTarget.Toggle))
                CancelHotkeyRecording();
            else
                ShowHotkeyConflict(isRestore ? restoreBinding : toggleBinding,
                    isRestore ? FooterRestoreLabel.Text : FooterToggleLabel.Text);
            return 0;
        }
        if (wParam == RestoreHotkey) HandleRestoreAll();
        else if (wParam == MiniModeHotkey) HandleMiniModeToggle();
        else if (wParam == FocusModeHotkey) HandleFocusModeHotkey();
        else if (wParam == QuickCommandHotkey) OpenQuickCommandPalette();
        else HandleToggleAction();
        return 0;
    }

    void HandleToggleAction()
    {
        if (viewportChild != null) _ = ChangeViewport(restoreOnly: true);
        else if (displayChild != null) _ = RestoreDisplayMode();
        else if (ModeTabs.SelectedIndex == 1) _ = ApplyDisplayMode(ActiveSessionOwner.Valorant);
        else if (ModeTabs.SelectedIndex == 2)
        {
            if (customDisplayMode) _ = ApplyDisplayMode(ActiveSessionOwner.CustomDisplay);
            else _ = ChangeViewport(restoreOnly: false, forCustomGame: true);
        }
        else _ = ChangeViewport(restoreOnly: false, forCustomGame: false);
    }

    void HandleRestoreAll()
    {
        displayConfirmDialogOpen = false;
        HideBackdrop("emergency_restore");
        EmergencyReleaseFocusMode();
        frameHoldSession.EmergencyRestore();
        if (miniModeSession?.IsActive == true)
        {
            miniModeSession.Restore();
            RefreshMiniModeUi();
        }
        if (viewportChild != null || viewportBusy) _ = ChangeViewport(restoreOnly: true);
        if (displayChild != null || displayBusy) _ = RestoreDisplayMode();
    }

    void ModeTabsChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || !IsLoaded || !ReferenceEquals(e.Source, ModeTabs)) return;
        ReleaseFocusModeForTransition("ModeTransitionActive");
        if (ModeTabs.SelectedIndex == 1) EnsureDisplayAndGpuScanned();
        else if (ModeTabs.SelectedIndex == 2)
        {
            EnsureDisplayAndGpuScanned();
            EnsureCustomWindowsScanned();
        }
        if (ModeTabs.SelectedContent is UIElement content) FadeIn(content);
        RefreshFocusModeTarget();
        Refresh();
    }

    void ToggleClick(object sender, RoutedEventArgs e) => _ = ChangeViewport(restoreOnly: false);
    void RestoreClick(object sender, RoutedEventArgs e) => _ = ChangeViewport(restoreOnly: true);
    void ScanDisplayClick(object sender, RoutedEventArgs e)
    {
        displayError = null;
        displayNotice = null;
        displayNoticeTitle = null;
        displayNoticeKind = DisplayNoticeKind.None;
        ScanDisplay(applySavedSelection: false);
        Refresh();
        ShowToast(Localization.T("Đã quét màn hình", "Display scan complete"));
    }
    void ValApplyClick(object sender, RoutedEventArgs e) => _ = ApplyDisplayMode();
    void ValConfirmClick(object sender, RoutedEventArgs e) => _ = ConfirmDisplayMode();
    void ValRevertClick(object sender, RoutedEventArgs e) => _ = RestoreDisplayMode();
    void ValRestoreClick(object sender, RoutedEventArgs e) => _ = RestoreDisplayMode();

    void SaveCurrentSettings(int? valWidth = null, int? valHeight = null, int? valHz = null, string? valDeviceName = null)
    {
        var current = ViewportSession.LoadSettings();
        int ptW = current.Width, ptH = current.Height;
        if (TryReadTargetSize(out int parsedW, out int parsedH, out _))
        {
            ptW = parsedW;
            ptH = parsedH;
        }
        int vw = valWidth ?? (ValResCombo.SelectedItem is ResComboItem r ? r.Option.Width : current.ValWidth);
        int vh = valHeight ?? (ValResCombo.SelectedItem is ResComboItem r2 ? r2.Option.Height : current.ValHeight);
        int vhz = valHz ?? (ValHzCombo.SelectedItem is HzComboItem h ? h.Hz : current.ValHz);
        string? vdev = valDeviceName ?? (ValMonitorCombo.SelectedItem as MonitorComboItem)?.Monitor.DeviceName ?? current.ValDeviceName;
        int cw = current.CustomWidth, ch = current.CustomHeight;
        if (TryReadCustomSize(out int parsedCw, out int parsedCh, out _))
        {
            cw = parsedCw;
            ch = parsedCh;
        }
        string? customProc = (CustomWindowCombo.SelectedItem as CustomWindowComboItem)?.Window.ProcessName ?? savedCustomProcessName ?? current.CustomGameProcess;
        var mmCfg = miniModeSession?.Config;
        string? stableKey = savedValMonitorStableKey ?? lastMonitorSnapshot?.SelectedMonitor?.StableKey ?? current.ValMonitorStableKey;
        ViewportSession.SaveSettings(new ViewportSession.SavedSettings(
            ptW, ptH, MinimizeToTrayCheck.IsChecked == true, vw, vh, vhz,
            ValAutoRestoreOnExit.IsChecked == true, StartWithWindows.IsChecked == true, vdev,
            Localization.CurrentLanguage, toggleBinding.CanonicalText, restoreBinding.CanonicalText,
            ptProfiles.Count > 0 ? [.. ptProfiles] : null,
            valProfiles.Count > 0 ? [.. valProfiles] : null,
            customProc,
            customDisplayMode ? "display" : "borderless",
            cw,
            ch,
            CustomAutoRestoreOnExit.IsChecked == true,
            FrameHoldEnabled: frameHoldEnabled,
            FrameHoldHotkey: frameHoldBinding.CanonicalText,
            MiniModeHotkey: miniModeBinding.CanonicalText,
            MiniModeSizePreset: mmCfg?.SizePreset.ToString() ?? current.MiniModeSizePreset,
            MiniModeCustomWidth: mmCfg?.CustomWidth ?? current.MiniModeCustomWidth,
            MiniModeCustomHeight: mmCfg?.CustomHeight ?? current.MiniModeCustomHeight,
            MiniModeAlwaysOnTop: mmCfg?.AlwaysOnTop ?? current.MiniModeAlwaysOnTop,
            MiniModeLeft: mmCfg?.SavedLeft ?? current.MiniModeLeft,
            MiniModeTop: mmCfg?.SavedTop ?? current.MiniModeTop,
            MiniModeSnapPosition: mmCfg?.SnapPosition.ToString() ?? current.MiniModeSnapPosition,
            MiniModeMagneticSnap: mmCfg?.MagneticSnap ?? current.MiniModeMagneticSnap,
            MiniModeMonitorId: mmCfg?.SavedMonitorId ?? current.MiniModeMonitorId,
            ValMonitorStableKey: stableKey,
            ValMonitorSelectionMode: valMonitorAutoDetect ? "AutoDetect" : "Manual",
            FocusModeEnabled: focusModeEnabled,
            FocusModeHotkey: focusModeBinding.CanonicalText,
            FocusModeConfinement: focusConfinementMode.ToString(),
            InspectorLiveMonitoring: inspectorLiveMonitoringPref,
            InspectorWindowWidth: savedInspectorWidth,
            InspectorWindowHeight: savedInspectorHeight,
            BackdropEnabled: backdropEnabled,
            BackdropOpacity: backdropOpacity,
            BackdropClickThrough: backdropClickThrough,
            QuickCommandHotkey: quickCommandBinding.CanonicalText));
    }

    void TrayOptionChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        SaveCurrentSettings();
    }

    void StartWithWindowsChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        SaveCurrentSettings();
        SyncStartupRegistry(StartWithWindows.IsChecked == true);
    }

    static bool IsStartupRegistryDisabled()
    {
#if VIEWPORT_FIXTURE
        return true;
#else
        return !string.IsNullOrEmpty(Environment.GetEnvironmentVariable("PTVIEWSCALE_FIXTURE"))
            || Environment.GetEnvironmentVariable("PTVIEWSCALE_NO_STARTUP_REG") == "1";
#endif
    }

    static void SyncStartupRegistry(bool enabled)
    {
        if (IsStartupRegistryDisabled()) return;
        try
        {
            const string runKeyPath = @"Software\Microsoft\Windows\CurrentVersion\Run";
            if (enabled)
            {
                if (Environment.ProcessPath is not { Length: > 0 } exePath) return;
                using var key = Registry.CurrentUser.CreateSubKey(runKeyPath, writable: true);
                key?.SetValue("PTViewScale", $"\"{exePath}\" --tray", RegistryValueKind.String);
            }
            else
            {
                using var key = Registry.CurrentUser.OpenSubKey(runKeyPath, writable: true);
                key?.DeleteValue("PTViewScale", throwOnMissingValue: false);
            }
        }
        catch { }
    }

    void ValAutoRestoreChanged(object sender, RoutedEventArgs e)
    {
        if (initializing) return;
        if (ValAutoRestoreOnExit.IsChecked != true) ResetValorantWatch();
        SaveCurrentSettings();
    }

    void ResetValorantWatch()
    {
        valorantSeenRunning = false;
        valorantExitedTicks = 0;
    }

    static string GetValorantProcessName()
    {
        string? overrideName = Environment.GetEnvironmentVariable("PTVIEWSCALE_VAL_PROCESS");
        return string.IsNullOrWhiteSpace(overrideName) ? "VALORANT-Win64-Shipping" : overrideName.Trim();
    }

    static bool IsValorantRunning()
    {
        var processes = Process.GetProcessesByName(GetValorantProcessName());
        try { return processes.Length > 0; }
        finally
        {
            foreach (var process in processes) process.Dispose();
        }
    }

    bool IsPlayTogetherTabActive() => ModeTabs.SelectedIndex == 0;

    void UpdateTimerCadence()
    {
        if (allowClose) return;
        if ((displayChild != null && !displayConfirmed) || viewportBusy || displayBusy)
        {
            var fast = TimeSpan.FromMilliseconds(250);
            if (timer.Interval != fast) timer.Interval = fast;
            if (!timer.IsEnabled) timer.Start();
            return;
        }
        if (!IsVisible && viewportChild == null && displayChild == null)
        {
            if (timer.IsEnabled) timer.Stop();
            return;
        }
        var slow = TimeSpan.FromMilliseconds(1000);
        if (timer.Interval != slow) timer.Interval = slow;
        if (!timer.IsEnabled) timer.Start();
    }

    void ShowFromTray()
    {
        trayRevealRequested = true;
        Loaded -= OnLoadedStartInTray;
        Opacity = 1;
        ShowActivated = true;
        ShowInTaskbar = true;
        if (!IsVisible) Show();
        if (WindowState == WindowState.Minimized) WindowState = WindowState.Normal;
        Activate();
        Refresh(pollTargetWindow: IsPlayTogetherTabActive());
    }

    void HideToTray()
    {
        toastTimer.Stop();
        ToastBanner.Visibility = Visibility.Collapsed;
        ShowInTaskbar = false;
        Hide();
        UpdateTimerCadence();
    }

    void QuitApplication()
    {
        forceExit = true;
        if (!viewportBusy && viewportChild == null && !displayBusy && displayChild == null)
        {
            allowClose = true;
            Close();
            return;
        }
        closeAfterRestore = true;
        if (viewportBusy) viewportRestorePending = true;
        else if (viewportChild != null) _ = ChangeViewport(restoreOnly: true);
        if (displayBusy) displayRestorePending = true;
        else if (displayChild != null) _ = RestoreDisplayMode();
    }

    void PresetClick(object sender, RoutedEventArgs e)
    {
        if (viewportBusy || viewportChild != null || sender is not Button { Tag: string tag }) return;
        var parts = tag.Split('x');
        if (parts.Length != 2) return;
        initializing = true;
        WidthInput.Text = parts[0];
        HeightInput.Text = parts[1];
        initializing = false;
        viewportError = null;
        UpdateSizePreview();
        Refresh();
    }

    void SizeInputChanged(object sender, TextChangedEventArgs e)
    {
        if (initializing) return;
        viewportError = null;
        UpdateSizePreview();
        Refresh();
    }

    bool TryReadTargetSize(out int width, out int height, out string? validationError)
    {
        height = 0;
        if (!int.TryParse(WidthInput.Text.Trim(), out width) || !int.TryParse(HeightInput.Text.Trim(), out height))
        {
            validationError = Localization.T(
                "Hãy nhập chiều rộng và chiều cao là số nguyên hợp lệ.",
                "Enter valid integer width and height values.");
            return false;
        }
        validationError = ViewportSession.ValidateSize(width, height);
        return validationError == null;
    }

    void ApplyPresetLabels(int monitorWidth, int monitorHeight)
    {
        ptMonitorW = monitorWidth;
        ptMonitorH = monitorHeight;
        var p1 = ViewportSession.ComputePreset(monitorWidth, 64, 9);
        var p2 = ViewportSession.ComputePreset(monitorWidth, 16, 3);
        var p3 = ViewportSession.ComputePreset(monitorWidth, 32, 9);
        SetPresetButton(Preset64x9, Preset64x9Label, Preset64x9Sub, "64:9", p1.Width, p1.Height);
        SetPresetButton(Preset16x3, Preset16x3Label, Preset16x3Sub, "16:3", p2.Width, p2.Height);
        SetPresetButton(Preset32x9, Preset32x9Label, Preset32x9Sub, "32:9", p3.Width, p3.Height);
        UpdateSizePreview();
    }

    static void SetPresetButton(Button button, TextBlock ratioLabel, TextBlock sizeSub, string ratio, int width, int height)
    {
        button.Tag = $"{width}x{height}";
        ratioLabel.Text = ratio;
        sizeSub.Text = $"{width}×{height}";
    }

    void PtVisualStageSizeChanged(object sender, SizeChangedEventArgs e) => UpdateSizePreview();

    void UpdateSizePreview()
    {
        if (PtVisualStageContainer is null || PtPreviewScreen is null) return;
        double stageW = PtVisualStageContainer.ActualWidth;
        if (stageW <= 0) stageW = 360.0;
        double stageH = Math.Max(PtVisualStageContainer.ActualHeight, PtVisualStageContainer.MinHeight);
        bool valid = TryReadTargetSize(out int width, out int height, out _);
        var layout = ViewportGeometry.Compute(stageW, stageH,
            ptMonitorW, ptMonitorH, valid ? width : ptMonitorW, valid ? height : ptMonitorH);
        double boxW = layout.DisplayWidth, boxH = layout.DisplayHeight;
        PtPreviewScreen.Width = boxW;
        PtPreviewScreen.Height = boxH;
        PtPreviewMonitorLabel.Text = $"{Localization.Obsidian.PreviewMonitorPrefix} {ptMonitorW}×{ptMonitorH}";
        PtSummaryText.Text = Localization.T($"Màn hình gốc: {ptMonitorW} × {ptMonitorH}", $"Native display: {ptMonitorW} × {ptMonitorH}");
        PtTechMonitorVal.Text = $"{ptMonitorW} × {ptMonitorH}";

        if (valid)
        {
            int a = width, b = height;
            while (b != 0) (a, b) = (b, a % b);
            string ratio = $"{width / a}:{height / a}";
            RatioText.Text = ratio;

            PtPreviewBand.Width = layout.ViewportWidth;
            PtPreviewBand.Height = layout.ViewportHeight;
            bool fullStackFits = layout.ViewportHeight >= 58.0;
            PtVisualLabel.Visibility = fullStackFits ? Visibility.Visible : Visibility.Collapsed;
            PtOutsideRatio.Visibility = PtOutsideSize.Visibility = fullStackFits ? Visibility.Collapsed : Visibility.Visible;
            PtOutsideRatio.Text = ratio;
            PtOutsideSize.Text = $"{width} × {height}";
            PtOutsideRatio.Margin = new Thickness(0, 0, 0, layout.ViewportHeight + 24);
            PtOutsideSize.Margin = new Thickness(0, layout.ViewportHeight + 24, 0, 0);
            PtVisualSubText.Visibility = fullStackFits ? Visibility.Visible : Visibility.Collapsed;
            PtPreviewBand.Opacity = 1.0;
            double technicalWidth = PtTechWireframeStage.ActualWidth;
            var techLayout = ViewportGeometry.Compute(technicalWidth > 0 ? technicalWidth : stageW,
                PtTechWireframeStage.Height, ptMonitorW, ptMonitorH, width, height);
            PtTechWireframeScreen.Width = techLayout.DisplayWidth;
            PtTechWireframeScreen.Height = techLayout.DisplayHeight;
            PtTechWireframeBand.Width = techLayout.ViewportWidth;
            PtTechWireframeBand.Height = techLayout.ViewportHeight;
            PtVisualRatioText.Text = ratio;
            PtVisualSizeText.Text = $"{width} × {height}";

            double fovGain = layout.RatioVs169;
            int offX = Math.Max(0, (ptMonitorW - width) / 2);
            int offY = Math.Max(0, (ptMonitorH - height) / 2);
            PtTechTargetVal.Text = $"{width} × {height}";
            PtTechOffsetVal.Text = $"X={offX}, Y={offY}";
            PtTechFovVal.Text = $"{fovGain:0.00}× vs 16:9";
            PtMetricResVal.Text = $"{width} × {height}";
            PtMetricAspectVal.Text = $"{layout.HeightPercentOfNative:0.#}%";
        }
        else
        {
            RatioText.Text = "--";
            PtPreviewBand.Width = Math.Min(140.0, boxW);
            PtPreviewBand.Height = Math.Min(42.0, boxH);
            PtVisualLabel.Visibility = Visibility.Visible;
            PtVisualSubText.Visibility = PtOutsideRatio.Visibility = PtOutsideSize.Visibility = Visibility.Collapsed;
            PtPreviewBand.Opacity = 0.35;
            PtVisualRatioText.Text = "--";
            PtVisualSizeText.Text = Localization.T("Kích thước không hợp lệ", "Invalid size");
            PtTechTargetVal.Text = "--";
            PtTechOffsetVal.Text = "--";
            PtTechFovVal.Text = "--";
            PtMetricResVal.Text = "--";
            PtMetricAspectVal.Text = "--";
        }

        var presets = new (Button Btn, TextBlock Sub)[]
        {
            (Preset64x9, Preset64x9Sub),
            (Preset16x3, Preset16x3Sub),
            (Preset32x9, Preset32x9Sub)
        };
        foreach (var (preset, sub) in presets)
        {
            bool selected = valid && preset.Tag is string tag && tag == $"{width}x{height}";
            preset.Background = selected ? PresetSelectedBg : PresetBg;
            preset.BorderBrush = selected ? PresetSelectedBorder : PresetBorder;
            sub.Foreground = selected ? PresetSubSelected : PresetSubMuted;
        }
    }

    void ScanDisplay(bool applySavedSelection)
    {
        var prevMonitor = ValMonitorCombo.SelectedItem as MonitorComboItem;
        var prevRes = ValResCombo.SelectedItem as ResComboItem;
        var prevHz = ValHzCombo.SelectedItem as HzComboItem;
        var scan = DisplayModeSession.ScanAllDisplays();
        lastScan = scan;

        if (!scan.Ok || scan.Monitors.Length == 0)
        {
            AppLogger.Warn($"Display scan failed: {scan.Error ?? "no active monitors"}");
            if (displayChild == null) origValWidth = origValHeight = origValHz = 0;
            ValMonitorInfo.Text = Localization.T("Không đọc được thông tin màn hình", "Unable to read display info");
            ValMonitorCombo.Visibility = Visibility.Collapsed;
            updatingCombos = true;
            ValMonitorCombo.ItemsSource = Array.Empty<MonitorComboItem>();
            ValMonitorCombo.SelectedItem = null;
            ValResCombo.ItemsSource = Array.Empty<ResComboItem>();
            ValHzCombo.ItemsSource = Array.Empty<HzComboItem>();
            updatingCombos = false;
            return;
        }

        var monitorItems = scan.Monitors.Select(BuildMonitorComboItem).ToList();
        var pickerSnapshot = RefreshMonitorPicker(scan, applySavedSelection);

        MonitorComboItem? selectedMonitorItem = null;
        if (pickerSnapshot.SelectedMonitor != null)
            selectedMonitorItem = monitorItems.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, pickerSnapshot.SelectedMonitor.DeviceName, StringComparison.OrdinalIgnoreCase));
        if (selectedMonitorItem == null && !applySavedSelection && prevMonitor != null)
            selectedMonitorItem = monitorItems.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, prevMonitor.Monitor.DeviceName, StringComparison.OrdinalIgnoreCase));
        if (selectedMonitorItem == null && applySavedSelection && !string.IsNullOrWhiteSpace(savedValDeviceName))
            selectedMonitorItem = monitorItems.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, savedValDeviceName, StringComparison.OrdinalIgnoreCase));
        selectedMonitorItem ??= monitorItems.FirstOrDefault(i => i.Monitor.IsPrimary) ?? monitorItems[0];

        updatingCombos = true;
        ValMonitorCombo.Visibility = Visibility.Collapsed;
        ValMonitorCombo.ItemsSource = monitorItems;
        ValMonitorCombo.SelectedItem = selectedMonitorItem;
        updatingCombos = false;

        PopulateMonitorModes(selectedMonitorItem.Monitor, applySavedSelection, prevRes, prevHz);
        PopulateCustomDisplayCombos(applySavedSelection);
        AppLogger.Info($"Display scan ok: {monitorItems.Count} monitor(s), selected={selectedMonitorItem.Monitor.DeviceName} ({selectedMonitorItem.Monitor.CurrentWidth}x{selectedMonitorItem.Monitor.CurrentHeight}@{selectedMonitorItem.Monitor.CurrentHz}Hz)");
    }

    void PopulateMonitorModes(
        DisplayModeSession.DisplayMonitorInfo monitor,
        bool applySavedSelection,
        ResComboItem? prevRes,
        HzComboItem? prevHz)
    {
        if (displayChild == null)
        {
            origValWidth = monitor.CurrentWidth;
            origValHeight = monitor.CurrentHeight;
            origValHz = monitor.CurrentHz;
        }
        string monName = string.IsNullOrWhiteSpace(monitor.FriendlyName) ? monitor.DeviceName : monitor.FriendlyName;
        ValMonitorInfo.Text = $"{monName} · {monitor.CurrentWidth}×{monitor.CurrentHeight} @ {monitor.CurrentHz} Hz";

        var ordered = monitor.Modes
            .OrderBy(o =>
            {
                bool isCurrent = o.Width == monitor.CurrentWidth && o.Height == monitor.CurrentHeight;
                if (isCurrent) return 3;
                if (o.AspectLabel is "4:3" or "5:4") return 0;
                if (o.AspectLabel == "16:10") return 1;
                return 2;
            })
            .ThenByDescending(o => o.Width)
            .ThenByDescending(o => o.Height)
            .Select(o =>
            {
                bool isCurrent = o.Width == monitor.CurrentWidth && o.Height == monitor.CurrentHeight;
                string suffix = isCurrent ? Localization.T(" (Hiện tại)", " (Current)")
                    : o.AspectLabel is "4:3" or "5:4" ? Localization.T(" (Gợi ý)", " (Recommended)")
                    : "";
                return new ResComboItem(o, $"{o.Width}×{o.Height} · {o.AspectLabel}{suffix}");
            })
            .ToList();

        ResComboItem? selectedRes = null;
        if (!applySavedSelection && prevRes != null)
            selectedRes = ordered.FirstOrDefault(i => i.Option.Width == prevRes.Option.Width && i.Option.Height == prevRes.Option.Height);
        if (selectedRes == null && applySavedSelection && savedValWidth > 0 && savedValHeight > 0)
            selectedRes = ordered.FirstOrDefault(i => i.Option.Width == savedValWidth && i.Option.Height == savedValHeight);
        selectedRes ??= ordered.FirstOrDefault(i => i.Option.Recommended) ?? ordered.FirstOrDefault();

        int? preferredHz = null;
        if (!applySavedSelection && prevHz != null && selectedRes != null && prevRes != null
            && selectedRes.Option.Width == prevRes.Option.Width && selectedRes.Option.Height == prevRes.Option.Height)
            preferredHz = prevHz.Hz;
        else if (applySavedSelection && savedValHz > 0 && selectedRes != null
            && selectedRes.Option.Width == savedValWidth && selectedRes.Option.Height == savedValHeight)
            preferredHz = savedValHz;

        updatingCombos = true;
        ValResCombo.ItemsSource = ordered;
        ValResCombo.SelectedItem = selectedRes;
        PopulateHzCombo(selectedRes?.Option, preferredHz);
        updatingCombos = false;
    }

    static MonitorComboItem BuildMonitorComboItem(DisplayModeSession.DisplayMonitorInfo m)
    {
        string monName = string.IsNullOrWhiteSpace(m.FriendlyName) ? m.DeviceName : m.FriendlyName;
        string shortDev = m.DeviceName.Replace(@"\\.\", "", StringComparison.Ordinal);
        string primaryTag = m.IsPrimary ? Localization.T(" · Chính", " · Primary") : "";
        return new MonitorComboItem(m, $"{monName} ({shortDev}{primaryTag}) · {m.CurrentWidth}×{m.CurrentHeight}");
    }

    void RebuildDisplayComboLabels()
    {
        if (lastScan is not { Ok: true, Monitors.Length: > 0 }) return;
        var prevMonitor = ValMonitorCombo.SelectedItem as MonitorComboItem;
        var prevRes = ValResCombo.SelectedItem as ResComboItem;
        var prevHz = ValHzCombo.SelectedItem as HzComboItem;

        var monitorItems = lastScan.Monitors.Select(BuildMonitorComboItem).ToList();
        var selectedMonitor = prevMonitor != null
            ? monitorItems.FirstOrDefault(i => string.Equals(i.Monitor.DeviceName, prevMonitor.Monitor.DeviceName, StringComparison.OrdinalIgnoreCase))
            : null;
        selectedMonitor ??= monitorItems.FirstOrDefault(i => i.Monitor.IsPrimary) ?? monitorItems[0];

        updatingCombos = true;
        ValMonitorCombo.ItemsSource = monitorItems;
        ValMonitorCombo.SelectedItem = selectedMonitor;
        PopulateMonitorModes(selectedMonitor.Monitor, applySavedSelection: false, prevRes, prevHz);
        updatingCombos = false;
    }

    void ValMonitorChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos || ValMonitorCombo.SelectedItem is not MonitorComboItem item) return;
        PopulateMonitorModes(item.Monitor, applySavedSelection: false, prevRes: null, prevHz: null);
        SaveCurrentSettings(valDeviceName: item.Monitor.DeviceName);
        displayError = null;
        displayNotice = null;
        displayNoticeTitle = null;
        displayNoticeKind = DisplayNoticeKind.None;
        Refresh();
    }

    void PopulateHzCombo(DisplayModeSession.ResolutionOption? option, int? preferredHz)
    {
        if (option == null || option.RefreshRatesHz.Length == 0)
        {
            ValHzCombo.ItemsSource = Array.Empty<HzComboItem>();
            ValHzCombo.SelectedItem = null;
            return;
        }
        var items = option.RefreshRatesHz
            .Select((hz, idx) => new HzComboItem(hz, idx == 0 ? $"{hz} Hz (Max)" : $"{hz} Hz"))
            .ToList();
        ValHzCombo.ItemsSource = items;
        ValHzCombo.SelectedItem = (preferredHz.HasValue ? items.FirstOrDefault(i => i.Hz == preferredHz.Value) : null) ?? items[0];
    }

    void ValResChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos) return;
        updatingCombos = true;
        PopulateHzCombo((ValResCombo.SelectedItem as ResComboItem)?.Option, preferredHz: null);
        updatingCombos = false;
        displayError = null;
        displayNotice = null;
        displayNoticeTitle = null;
        displayNoticeKind = DisplayNoticeKind.None;
        Refresh();
    }

    void ValHzChanged(object sender, SelectionChangedEventArgs e)
    {
        if (initializing || updatingCombos) return;
        displayError = null;
        displayNotice = null;
        displayNoticeTitle = null;
        displayNoticeKind = DisplayNoticeKind.None;
        Refresh();
    }

    async Task ChangeViewport(bool restoreOnly, bool forCustomGame = false)
    {
        if (viewportBusy)
        {
            viewportRestorePending |= restoreOnly;
            return;
        }
        ReleaseFocusModeForTransition("wide_view_transition");
        if (restoreOnly && viewportChild == null) return;
        if (viewportChild == null && !canRestore) return;
        bool isCustom = viewportChild != null ? activeSessionOwner == ActiveSessionOwner.CustomBorderless : forCustomGame;
        if (viewportChild == null && !isCustom && miniModeSession?.IsActive == true)
        {
            viewportError = Localization.T(
                "Đang bật Mini Mode — hãy bấm Khôi phục trước khi bật Khung rộng.",
                "Mini Mode is active — click Restore before enabling Wide View.");
            Refresh();
            return;
        }
        if (viewportChild == null && (displayChild != null || displayBusy))
        {
            string msg = Localization.T(
                "Đang bật chế độ màn hình. Hãy khôi phục trước khi bật khung rộng.",
                "Display mode is active. Restore it before enabling wide view.");
            if (isCustom) customError = msg;
            else viewportError = msg;
            Refresh();
            return;
        }
        string command = "restore";
        ViewportSession.ViewportCommand? jsonCommand = null;
        string? pendingLabel = null;
        string? targetProcess = null;
        nint targetHwnd = 0;
        if (viewportChild == null)
        {
            if (isCustom)
            {
                if (CustomWindowCombo.SelectedItem is not CustomWindowComboItem selectedWin)
                {
                    customError = Localization.CustomGame.StatusSelectWindow;
                    Refresh();
                    return;
                }
                if (selectedWin.Window.IsElevated && !CustomWindowScanner.IsCurrentProcessElevated())
                {
                    customError = Localization.T(
                        "Không đủ quyền chỉnh cửa sổ game (game đang chạy quyền Admin). Hãy chạy PT ViewScale bằng Run as administrator.",
                        "Insufficient permissions to modify the game window (game is running as Administrator). Run PT ViewScale as administrator.");
                    Refresh();
                    return;
                }
                if (!TryReadCustomSize(out int cw, out int ch, out string? cErr))
                {
                    customError = cErr;
                    Refresh();
                    return;
                }
                targetProcess = selectedWin.Window.ProcessName;
                targetHwnd = selectedWin.Window.Hwnd;
                SaveCurrentSettings();
                jsonCommand = new ViewportSession.ViewportCommand("apply", cw, ch, targetProcess, targetHwnd);
                pendingLabel = $"{cw}×{ch}";
            }
            else
            {
                if (!TryReadTargetSize(out int width, out int height, out string? validationError))
                {
                    viewportError = validationError;
                    Refresh();
                    return;
                }
                SaveCurrentSettings();
                command = $"apply {width} {height}";
                pendingLabel = $"{width}×{height}";
            }
        }
        viewportBusy = true;
        if (isCustom)
        {
            customError = null;
            customNotice = null;
            customNoticeTitle = null;
        }
        else
        {
            viewportError = null;
        }
        Refresh();
        try
        {
            viewportChild ??= ViewportSession.StartChild(targetProcess);
            var reply = jsonCommand != null
                ? await ViewportSession.Request(viewportChild, jsonCommand)
                : await ViewportSession.Request(viewportChild, command);
            string? translatedError = Localization.TranslateKnownMessage(reply.Error);
            if (isCustom) customError = translatedError;
            else viewportError = translatedError;
            if (reply.Active && pendingLabel != null)
            {
                if (isCustom)
                {
                    activeSessionOwner = ActiveSessionOwner.CustomBorderless;
                    activeCustomProcessName = targetProcess;
                    activeCustomHwnd = targetHwnd;
                    appliedCustomLabel = pendingLabel;
                    AppLogger.Info($"Custom game borderless applied: {targetProcess} {pendingLabel}");
                }
                else
                {
                    activeSessionOwner = ActiveSessionOwner.PlayTogether;
                    appliedPtLabel = pendingLabel;
                    AppLogger.Info($"Play Together wide view applied: {pendingLabel}");
                }
                SyncBackdropForActiveViewport();
            }
            else if (!reply.Active && reply.Error == null)
            {
                AppLogger.Info(isCustom ? "Custom game borderless restored" : "Play Together wide view restored");
            }
            else if (reply.Error != null)
            {
                AppLogger.Warn($"{(isCustom ? "Custom game" : "Play Together")} {command} error: {reply.Error}");
            }
            if (!reply.Active)
            {
                await viewportChild.WaitForExitAsync();
                DropViewportChild();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error($"{(isCustom ? "Custom game" : "Play Together")} {command} failed", ex);
            string err = Localization.T(
                $"Không xác minh được trạng thái cửa sổ: {ex.Message}",
                $"Unable to verify window state: {ex.Message}");
            if (viewportChild != null)
            {
                DropViewportChild();
                err += Localization.T(
                    " Đã yêu cầu tiến trình khôi phục kiểm tra lại.",
                    " Requested restore watchdog to re-check.");
            }
            if (isCustom) customError = err;
            else viewportError = err;
        }
        finally
        {
            viewportBusy = false;
            Refresh();
        }
        string? latestErr = isCustom ? customError : viewportError;
        bool retryRestore = viewportRestorePending || closeAfterRestore && latestErr == null;
        viewportRestorePending = false;
        if (viewportChild != null && retryRestore)
        {
            await ChangeViewport(restoreOnly: true);
            return;
        }
        TryFinishCloseAfterRestore(latestErr);
    }

    async Task ApplyDisplayMode(ActiveSessionOwner owner = ActiveSessionOwner.Valorant)
    {
        if (displayBusy || displayChild != null || !canRestore) return;
        ReleaseFocusModeForTransition("display_mode_transition");
        bool isCustom = owner == ActiveSessionOwner.CustomDisplay;
        if (viewportChild != null || viewportBusy)
        {
            string msg = Localization.T(
                "Đang bật khung rộng. Hãy khôi phục trước khi đổi chế độ màn hình.",
                "Wide view is active. Restore it before switching display mode.");
            if (isCustom) customError = msg;
            else displayError = msg;
            Refresh();
            return;
        }
        if (lastScan is not { Ok: true } || lastScan.Monitors.Length == 0)
        {
            ScanDisplay(applySavedSelection: false);
            if (lastScan is not { Ok: true } || lastScan.Monitors.Length == 0)
            {
                string msg = Localization.TranslateKnownMessage(lastScan?.Error)
                    ?? Localization.T("Không thể quét màn hình.", "Unable to scan displays.");
                if (isCustom) customError = msg;
                else displayError = msg;
                Refresh();
                return;
            }
        }
        string? customProc = null;
        if (isCustom)
        {
            if (CustomWindowCombo.SelectedItem is not CustomWindowComboItem selectedWin)
            {
                customError = Localization.CustomGame.StatusSelectWindow;
                Refresh();
                return;
            }
            customProc = selectedWin.Window.ProcessName;
        }
        var resCombo = isCustom ? CustomResCombo : ValResCombo;
        var hzCombo = isCustom ? CustomHzCombo : ValHzCombo;
        var monCombo = isCustom ? CustomMonitorCombo : ValMonitorCombo;
        if (resCombo.SelectedItem is not ResComboItem res || hzCombo.SelectedItem is not HzComboItem hz)
        {
            string msg = Localization.T(
                "Hãy chọn độ phân giải và tần số quét hợp lệ.",
                "Select a valid resolution and refresh rate.");
            if (isCustom) customError = msg;
            else displayError = msg;
            Refresh();
            return;
        }
        var selectedMonitor = (monCombo.SelectedItem as MonitorComboItem)?.Monitor
            ?? lastScan.Monitors.FirstOrDefault(m => m.IsPrimary)
            ?? lastScan.Monitors[0];

        if (!isCustom && lastMonitorSnapshot != null &&
            !MonitorPicker.MonitorPickerService.CanApplyToMonitor(lastMonitorSnapshot, selectedMonitor.DeviceName, out string? errVi, out string? errEn))
        {
            displayError = Localization.T(errVi ?? "Màn hình đã chọn không còn hoạt động.", errEn ?? "Selected monitor is no longer active.");
            Refresh();
            return;
        }

        if (isCustom) SaveCurrentSettings();
        else
        {
            savedValMonitorStableKey = MonitorPicker.MonitorIdentity.BuildStableKey(selectedMonitor);
            SaveCurrentSettings(res.Option.Width, res.Option.Height, hz.Hz, selectedMonitor.DeviceName);
        }
        activeSessionOwner = owner;
        activeCustomProcessName = customProc;
        activeValDeviceName = selectedMonitor.DeviceName;
        displayBusy = true;
        if (isCustom)
        {
            customError = null;
            customNotice = null;
            customNoticeTitle = null;
        }
        else
        {
            displayError = null;
            displayNotice = null;
            displayNoticeTitle = null;
            displayNoticeKind = DisplayNoticeKind.None;
        }
        displayConfirmed = false;
        displayConfirmDeadline = null;
        ResetValorantWatch();
        ResetCustomProcessWatch();
        Refresh();
        try
        {
            displayChild = DisplayModeSession.StartChild();
            var reply = await DisplayModeSession.Request(displayChild, $"apply {res.Option.Width} {res.Option.Height} {hz.Hz} {selectedMonitor.DeviceName}");
            if (reply.Active)
            {
                displayConfirmed = reply.Confirmed;
                displayConfirmDeadline = Stopwatch.StartNew();
                appliedValLabel = $"{res.Option.Width}×{res.Option.Height} @ {hz.Hz} Hz";
                appliedValCompactLabel = $"{res.Option.Width}×{res.Option.Height} · {hz.Hz}Hz";
                AppLogger.Info($"{(isCustom ? $"Custom ({customProc})" : "Valorant")} display applied (awaiting confirm): {selectedMonitor.DeviceName} {res.Option.Width}x{res.Option.Height}@{hz.Hz}Hz");
                ScanDisplay(applySavedSelection: false);
            }
            else
            {
                AppLogger.Warn($"{(isCustom ? "Custom" : "Valorant")} display apply rejected: {reply.Error}");
                string? err = Localization.TranslateKnownMessage(reply.Error);
                if (isCustom) customError = err;
                else displayError = err;
                await displayChild.WaitForExitAsync();
                DropDisplayChild();
            }
        }
        catch (Exception ex)
        {
            AppLogger.Error($"{(isCustom ? "Custom" : "Valorant")} display apply failed", ex);
            string err = Localization.T(
                $"Không thể áp dụng chế độ màn hình: {ex.Message}",
                $"Unable to apply display mode: {ex.Message}");
            if (isCustom) customError = err;
            else displayError = err;
            DropDisplayChild();
        }
        finally
        {
            displayBusy = false;
            Refresh();
        }
        bool shouldRestore = (displayRestorePending || closeAfterRestore) && displayChild != null;
        displayRestorePending = false;
        if (shouldRestore)
        {
            await RestoreDisplayMode();
            return;
        }
        if (displayChild != null && !displayConfirmed && !closeAfterRestore && IsVisible)
        {
            string modeTag = isCustom ? "Display Mode" : "True Stretched";
            string summary = $"{origValWidth}×{origValHeight} @ {origValHz} Hz  →  {appliedValLabel} | {modeTag}";
            int remSecs = Math.Max(1, 15 - (int)Math.Ceiling(displayConfirmDeadline?.Elapsed.TotalSeconds ?? 0));
            bool keep;
            displayConfirmDialogOpen = true;
            ValConfirmBanner.Visibility = Visibility.Collapsed;
            CustomConfirmBanner.Visibility = Visibility.Collapsed;
            try
            {
                keep = UI.ObsidianConfirmDialog.Confirm(this, summary, !Localization.IsEnglish, remSecs);
            }
            finally
            {
                displayConfirmDialogOpen = false;
            }
            if (keep && displayChild != null && !displayConfirmed)
                await ConfirmDisplayMode();
            else if (!keep && displayChild != null && !displayConfirmed)
                await RestoreDisplayMode();
        }
        TryFinishCloseAfterRestore(isCustom ? customError : displayError);
    }

    async Task ConfirmDisplayMode()
    {
        if (displayChild == null || displayConfirmed) return;
        if (displayBusy) return;
        bool isCustom = activeSessionOwner == ActiveSessionOwner.CustomDisplay;
        displayBusy = true;
        if (isCustom) customError = null;
        else displayError = null;
        Refresh();
        try
        {
            var reply = await DisplayModeSession.Request(displayChild, "confirm");
            if (reply.Active && reply.Confirmed)
            {
                displayConfirmed = true;
                displayConfirmDeadline = null;
                if (isCustom)
                {
                    customNotice = null;
                    customNoticeTitle = null;
                }
                else
                {
                    displayNotice = null;
                    displayNoticeTitle = null;
                    displayNoticeKind = DisplayNoticeKind.None;
                }
                ResetValorantWatch();
                ResetCustomProcessWatch();
                AppLogger.Info($"{(isCustom ? "Custom" : "Valorant")} display confirmed: {appliedValLabel}");
            }
            else if (!reply.Active)
            {
                ApplyDisplayExitReply(reply, Localization.T(
                    "Tiến trình khôi phục màn hình đã dừng bất ngờ.",
                    "Display restore watchdog stopped unexpectedly."));
                await displayChild.WaitForExitAsync();
                DropDisplayChild();
                ScanDisplay(applySavedSelection: false);
            }
            else
            {
                string err = Localization.TranslateKnownMessage(reply.Error)
                    ?? Localization.T("Không xác nhận được cấu hình màn hình.", "Unable to confirm display configuration.");
                if (isCustom) customError = err;
                else displayError = err;
                if (displayChild.HasExited)
                {
                    DropDisplayChild();
                    ScanDisplay(applySavedSelection: false);
                }
            }
        }
        catch (Exception ex)
        {
            if (TryConsumeExitedDisplayReply(out var exitedReply))
            {
                ApplyDisplayExitReply(exitedReply, Localization.T(
                    $"Không xác nhận được cấu hình màn hình: {ex.Message}",
                    $"Unable to confirm display configuration: {ex.Message}"));
                DropDisplayChild();
                ScanDisplay(applySavedSelection: false);
            }
            else
            {
                string err = Localization.T(
                    $"Không xác nhận được cấu hình màn hình: {ex.Message}",
                    $"Unable to confirm display configuration: {ex.Message}");
                if (isCustom) customError = err;
                else displayError = err;
                DropDisplayChild();
            }
        }
        finally
        {
            displayBusy = false;
            Refresh();
        }
        bool shouldRestore = (displayRestorePending || closeAfterRestore) && displayChild != null;
        displayRestorePending = false;
        if (shouldRestore)
        {
            await RestoreDisplayMode();
            return;
        }
        TryFinishCloseAfterRestore(isCustom ? customError : displayError);
    }

    async Task RestoreDisplayMode(string? autoRestoreDetail = null)
    {
        if (displayBusy)
        {
            displayRestorePending = true;
            return;
        }
        if (displayChild == null) return;
        bool isCustom = activeSessionOwner == ActiveSessionOwner.CustomDisplay;
        displayBusy = true;
        if (isCustom)
        {
            customError = null;
            customNotice = null;
            customNoticeTitle = null;
        }
        else
        {
            displayError = null;
            displayNotice = null;
            displayNoticeTitle = null;
            displayNoticeKind = DisplayNoticeKind.None;
        }
        Refresh();
        try
        {
            var reply = await DisplayModeSession.Request(displayChild, "restore");
            if (!reply.Active)
            {
                ApplyDisplayExitReply(reply, null);
                string? activeErr = isCustom ? customError : displayError;
                string? activeNotice = isCustom ? customNotice : displayNotice;
                if (activeErr == null && activeNotice == null && autoRestoreDetail != null)
                {
                    if (isCustom)
                    {
                        customNoticeTitle = Localization.CustomGame.AutoRestoredNotice;
                        customNotice = autoRestoreDetail;
                        AppLogger.Info("Custom display auto-restored after game exit");
                    }
                    else
                    {
                        displayNoticeKind = DisplayNoticeKind.AutoRestoreOnExit;
                        displayNoticeTitle = Localization.T("Đã tự khôi phục sau khi Valorant thoát", "Auto-restored after Valorant exited");
                        displayNotice = autoRestoreDetail;
                        AppLogger.Info("Valorant display auto-restored after game exit");
                    }
                }
                else if (activeErr != null)
                {
                    AppLogger.Warn($"{(isCustom ? "Custom" : "Valorant")} display restore error: {activeErr}");
                }
                else
                {
                    AppLogger.Info($"{(isCustom ? "Custom" : "Valorant")} display restored");
                }
                await displayChild.WaitForExitAsync();
                DropDisplayChild();
                ScanDisplay(applySavedSelection: false);
            }
            else
            {
                string err = Localization.TranslateKnownMessage(reply.Error)
                    ?? Localization.T("Chưa khôi phục được màn hình gốc.", "Original display mode has not been restored yet.");
                if (isCustom) customError = err;
                else displayError = err;
                if (displayChild.HasExited)
                {
                    DropDisplayChild();
                    ScanDisplay(applySavedSelection: false);
                }
            }
        }
        catch (Exception ex)
        {
            if (TryConsumeExitedDisplayReply(out var exitedReply))
            {
                ApplyDisplayExitReply(exitedReply, Localization.T(
                    $"Không khôi phục được màn hình: {ex.Message}",
                    $"Unable to restore display: {ex.Message}"));
                string? activeErr = isCustom ? customError : displayError;
                string? activeNotice = isCustom ? customNotice : displayNotice;
                if (activeErr == null && activeNotice == null && autoRestoreDetail != null)
                {
                    if (isCustom)
                    {
                        customNoticeTitle = Localization.CustomGame.AutoRestoredNotice;
                        customNotice = autoRestoreDetail;
                    }
                    else
                    {
                        displayNoticeKind = DisplayNoticeKind.AutoRestoreOnExit;
                        displayNoticeTitle = Localization.T("Đã tự khôi phục sau khi Valorant thoát", "Auto-restored after Valorant exited");
                        displayNotice = autoRestoreDetail;
                    }
                }
                DropDisplayChild();
                ScanDisplay(applySavedSelection: false);
            }
            else
            {
                string err = Localization.T(
                    $"Không khôi phục được màn hình: {ex.Message}",
                    $"Unable to restore display: {ex.Message}");
                if (isCustom) customError = err;
                else displayError = err;
                DropDisplayChild();
            }
        }
        finally
        {
            displayBusy = false;
            Refresh();
        }
        TryFinishCloseAfterRestore(isCustom ? customError : displayError);
    }

    static bool IsAutoRevertNotice(string? message) =>
        message != null && message.StartsWith("Hết thời gian xác nhận 15 giây", StringComparison.Ordinal);

    void ApplyDisplayExitReply(DisplayModeSession.Reply? reply, string? fallbackError)
    {
        bool isCustom = activeSessionOwner == ActiveSessionOwner.CustomDisplay;
        if (reply is { Active: false } && IsAutoRevertNotice(reply.Error))
        {
            if (isCustom)
            {
                customNoticeTitle = null;
                customNotice = reply.Error;
                customError = null;
            }
            else
            {
                displayNoticeKind = DisplayNoticeKind.AutoRevertTimeout;
                displayNoticeTitle = null;
                displayNotice = reply.Error;
                displayError = null;
            }
            return;
        }
        string? err = Localization.TranslateKnownMessage(reply?.Error) ?? fallbackError;
        if (isCustom)
        {
            customNoticeTitle = null;
            customNotice = null;
            customError = err;
        }
        else
        {
            displayNoticeKind = DisplayNoticeKind.None;
            displayNoticeTitle = null;
            displayNotice = null;
            displayError = err;
        }
    }

    bool TryConsumeExitedDisplayReply(out DisplayModeSession.Reply? reply)
    {
        reply = null;
        if (displayChild == null || !displayChild.HasExited) return false;
        try
        {
            string? line = displayChild.StandardOutput.ReadLine();
            if (!string.IsNullOrWhiteSpace(line))
                reply = JsonSerializer.Deserialize<DisplayModeSession.Reply>(line);
            return true;
        }
        catch { return true; }
    }

    void TryFinishCloseAfterRestore(string? latestError)
    {
        if (!closeAfterRestore)
        {
            if (latestError != null && !IsVisible) ShowFromTray();
            return;
        }
        if (viewportBusy || displayBusy) return;
        if (latestError != null || viewportChild != null || displayChild != null)
        {
            closeAfterRestore = false;
            forceExit = false;
            if (!IsVisible) ShowFromTray();
            if (UI.ObsidianConfirmDialog.ConfirmAction(
                this,
                Localization.T("Không thể khôi phục trước khi thoát", "Could not restore before exiting"),
                Localization.T("Không khôi phục được tự động. Bạn có muốn thoát PT ViewScale luôn không?",
                    "Automatic restore failed. Exit PT ViewScale anyway?"),
                latestError ?? "",
                Localization.T("Thoát luôn", "Exit anyway"),
                Localization.T("Ở lại", "Stay")))
            {
                allowClose = true;
                Close();
            }
            else frameHoldSession.SetEnabled(frameHoldEnabled);
            return;
        }
        closeAfterRestore = false;
        allowClose = true;
        Close();
    }

    void OnTimerTick()
    {
        tickCounter++;
        PollMonitorPickerOnTick();
        bool oneSecondElapsed = timer.Interval.TotalMilliseconds >= 1000 || tickCounter % 4 == 0;
        if (oneSecondElapsed)
        {
            RefreshFocusModeTarget();
            RefreshFocusModeUi();
        }
        bool childStateChanged = false;
        if (!viewportBusy && viewportChild?.HasExited == true)
        {
            bool wasCustom = activeSessionOwner == ActiveSessionOwner.CustomBorderless;
            DropViewportChild();
            childStateChanged = true;
            AppLogger.Error("Viewport restore watchdog exited unexpectedly");
            string err = Localization.T(
                "Tiến trình khôi phục đã dừng bất ngờ. Hãy kiểm tra cửa sổ game.",
                "Viewport restore watchdog stopped unexpectedly. Check the game window.");
            if (wasCustom) customError = err;
            else viewportError = err;
        }
        if (!displayBusy && displayChild?.HasExited == true)
        {
            childStateChanged = true;
            bool isCustom = activeSessionOwner == ActiveSessionOwner.CustomDisplay;
            bool hadReply = TryConsumeExitedDisplayReply(out var reply);
            if (!displayConfirmed && hadReply && reply is { Active: false } && IsAutoRevertNotice(reply.Error))
            {
                AppLogger.Info($"{(isCustom ? "Custom" : "Valorant")} display auto-reverted after 15s confirmation timeout");
                if (isCustom)
                {
                    customNoticeTitle = null;
                    customNotice = reply.Error;
                    customError = null;
                }
                else
                {
                    displayNoticeKind = DisplayNoticeKind.AutoRevertTimeout;
                    displayNoticeTitle = null;
                    displayNotice = reply.Error;
                    displayError = null;
                }
            }
            else
            {
                string err = Localization.TranslateKnownMessage(reply?.Error)
                    ?? Localization.T("Tiến trình khôi phục màn hình đã dừng bất ngờ.", "Display restore watchdog stopped unexpectedly.");
                if (isCustom)
                {
                    customNoticeTitle = null;
                    customNotice = null;
                    customError = err;
                }
                else
                {
                    displayNoticeKind = DisplayNoticeKind.None;
                    displayNoticeTitle = null;
                    displayNotice = null;
                    displayError = err;
                }
                AppLogger.Error($"Display restore watchdog exited unexpectedly: {reply?.Error ?? "no reply"}");
            }
            DropDisplayChild();
            ScanDisplay(applySavedSelection: false);
            string? activeErr = isCustom ? customError : displayError;
            if (activeErr != null)
            {
                if (closeAfterRestore) frameHoldSession.SetEnabled(frameHoldEnabled);
                closeAfterRestore = false;
                forceExit = false;
                if (!IsVisible) ShowFromTray();
            }
            else if (closeAfterRestore)
            {
                TryFinishCloseAfterRestore(null);
            }
        }
        if (oneSecondElapsed)
        {
            if (displayChild != null && displayConfirmed && !displayBusy)
            {
                if (activeSessionOwner == ActiveSessionOwner.Valorant && ValAutoRestoreOnExit.IsChecked == true)
                {
                    if (IsValorantRunning())
                    {
                        valorantSeenRunning = true;
                        valorantExitedTicks = 0;
                    }
                    else if (valorantSeenRunning && ++valorantExitedTicks >= 2)
                    {
                        ResetValorantWatch();
                        _ = RestoreDisplayMode(Localization.T("Màn hình đã trở về cấu hình gốc.", "Display returned to original configuration."));
                    }
                }
                else if (activeSessionOwner == ActiveSessionOwner.CustomDisplay
                    && CustomAutoRestoreOnExit.IsChecked == true
                    && !string.IsNullOrWhiteSpace(activeCustomProcessName))
                {
                    if (IsProcessRunning(activeCustomProcessName))
                    {
                        customProcessSeenRunning = true;
                        customProcessExitedTicks = 0;
                    }
                    else if (customProcessSeenRunning && ++customProcessExitedTicks >= 2)
                    {
                        ResetCustomProcessWatch();
                        _ = RestoreDisplayMode(Localization.T("Màn hình đã trở về cấu hình gốc.", "Display returned to original configuration."));
                    }
                }
            }
            else if (!displayBusy)
            {
                ResetValorantWatch();
                ResetCustomProcessWatch();
            }
        }
        if (!IsVisible && !childStateChanged)
            return;
        Refresh(pollTargetWindow: oneSecondElapsed && IsVisible && IsPlayTogetherTabActive());
    }

    void Refresh(bool pollTargetWindow = true)
    {
        RefreshFrameHoldConflict();
        UpdateSettingsFooter();
        bool shouldPollPt = pollTargetWindow && IsPlayTogetherTabActive() && (IsVisible || (!startInTray && !IsLoaded && hwnd != 0));
        RefreshPlayTogether(shouldPollPt);
        RefreshValorant();
        RefreshCustomGame();
        RefreshHeaderPill();
        RefreshHotkeyFooter();
        RefreshBottomBar();
        RefreshTray();
        UpdateTimerCadence();
    }

    void RefreshBottomBar()
    {
        int tab = ModeTabs.SelectedIndex;
        BottomPtStatus.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        BottomValStatus.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        BottomCustomStatus.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;
        BottomPtActions.Visibility = tab == 0 ? Visibility.Visible : Visibility.Collapsed;
        BottomValActions.Visibility = tab == 1 ? Visibility.Visible : Visibility.Collapsed;
        BottomCustomActions.Visibility = tab == 2 ? Visibility.Visible : Visibility.Collapsed;

        var hotkeys = (toggleBinding, restoreBinding);
        if (renderedBottomHotkeys == hotkeys) return;
        BottomHotkeyBadges.Children.Clear();
        var keycapStyle = (Style)FindResource("Keycap");
        var keycapTextStyle = (Style)FindResource("KeycapText");
        void AddKeycaps(string[] caps)
        {
            for (int i = 0; i < caps.Length; i++)
            {
                BottomHotkeyBadges.Children.Add(new Border
                {
                    Style = keycapStyle,
                    Margin = new Thickness(0, 0, i == caps.Length - 1 ? 0 : 3, 0),
                    Child = new TextBlock { Style = keycapTextStyle, Text = caps[i], FontSize = 10.5 }
                });
            }
        }
        AddKeycaps(toggleBinding.Keycaps);
        BottomHotkeyBadges.Children.Add(new TextBlock
        {
            Text = "/",
            FontFamily = new FontFamily("Consolas"),
            FontSize = 11,
            Foreground = DotMuted,
            VerticalAlignment = VerticalAlignment.Center,
            Margin = new Thickness(5, 0, 5, 0)
        });
        AddKeycaps(restoreBinding.Keycaps);
        renderedBottomHotkeys = hotkeys;
    }

    void RefreshHeaderPill()
    {
        if (viewportChild != null)
        {
            HeaderSessionPill.Visibility = Visibility.Visible;
            HeaderSessionPill.Background = PillActiveBg;
            HeaderSessionPill.BorderBrush = PillActiveBorder;
            HeaderSessionDot.Fill = DotActive;
            HeaderSessionText.Foreground = PillActiveText;
            HeaderSessionText.Text = activeSessionOwner == ActiveSessionOwner.CustomBorderless
                ? $"APP · {appliedCustomLabel ?? Localization.T("Đang bật", "Active")}"
                : $"PT · {appliedPtLabel ?? Localization.T("Đang bật", "Active")}";
        }
        else if (displayChild != null)
        {
            HeaderSessionPill.Visibility = Visibility.Visible;
            if (!displayConfirmed)
            {
                HeaderSessionPill.Background = PillWarnBg;
                HeaderSessionPill.BorderBrush = PillWarnBorder;
                HeaderSessionDot.Fill = DotWarn;
                HeaderSessionText.Foreground = PillWarnText;
            }
            else
            {
                HeaderSessionPill.Background = PillActiveBg;
                HeaderSessionPill.BorderBrush = PillActiveBorder;
                HeaderSessionDot.Fill = DotActive;
                HeaderSessionText.Foreground = PillActiveText;
            }
            string prefix = activeSessionOwner == ActiveSessionOwner.CustomDisplay ? "APP" : "VAL";
            HeaderSessionText.Text = $"{prefix} · {appliedValCompactLabel ?? Localization.T("Đang bật", "Active")}";
        }
        else
        {
            HeaderSessionPill.Visibility = Visibility.Collapsed;
        }
    }

    void RefreshPlayTogether(bool pollTargetWindow)
    {
        string state = StateText.Text;
        string detail = DetailText.Text;
        Brush dot = StatusDot.Fill;
        nint? polledTarget = null;

        bool ptActive = viewportChild != null && activeSessionOwner == ActiveSessionOwner.PlayTogether;
        bool otherActive = displayChild != null || displayBusy || (viewportChild != null && !ptActive);

        if (viewportBusy)
        {
            (state, detail) = (
                Localization.T("Đang xử lý…", "Working…"),
                Localization.T("Đang kiểm tra và cập nhật cửa sổ game.", "Checking and updating the game window."));
            dot = DotWarn;
        }
        else if (ptActive)
        {
            (state, detail) = (
                Localization.T("Khung rộng đang bật", "Wide view active"),
                Localization.T("Bấm Khôi phục để trở về khung lúc đầu.", "Click Restore to return to the original window."));
            dot = DotActive;
        }
        else if (otherActive)
        {
            (state, detail) = (
                Localization.T("Phiên khác đang bật", "Another session is active"),
                Localization.T("Hãy khôi phục phiên đang chạy trước khi bật khung rộng Play Together.", "Restore the active session before enabling Play Together wide view."));
            dot = DotWarn;
        }
        else if (pollTargetWindow || string.IsNullOrEmpty(state))
        {
            (state, detail) = (
                Localization.T("Chưa thấy game", "Game not found"),
                Localization.T("Mở Play Together ở chế độ cửa sổ, rồi bật khung rộng.", "Open Play Together in windowed mode, then enable wide view."));
            dot = DotMuted;
            try
            {
                nint target = ViewportSession.FindTarget().Hwnd;
                polledTarget = target;
                if (target != 0)
                {
                    bool minimized = Native.IsIconic(target);
                    (state, detail) = minimized
                        ? (Localization.T("Game đang thu nhỏ", "Game is minimized"),
                           Localization.T("Mở lại cửa sổ game trước khi bật khung rộng.", "Restore the game window before enabling wide view."))
                        : (Localization.T("Khung bình thường", "Normal window"),
                           Localization.T("Đã tìm thấy game. Có thể bật khung rộng.", "Game found. Ready to enable wide view."));
                    dot = minimized ? DotWarn : DotReady;
                }
            }
            catch (Exception ex) { detail = Localization.TranslateKnownMessage(ex.Message) ?? ex.Message; }
        }

        if (viewportError != null)
        {
            (state, detail) = (
                viewportChild != null
                    ? Localization.T("Cần khôi phục cửa sổ", "Window restore needed")
                    : Localization.T("Cần kiểm tra", "Check required"),
                Localization.TranslateKnownMessage(viewportError) ?? viewportError);
            dot = DotError;
        }

        bool changed = StateText.Text != state || DetailText.Text != detail;
        StateText.Text = state;
        DetailText.Text = detail;
        DetailText.ToolTip = detail;
        StatusDot.Fill = dot;
        if (changed) UIElementAutomationPeer.CreatePeerForElement(DetailText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

        ToggleButton.Content = !ptActive
            ? Localization.T("_Bật khung rộng", "_Enable wide view")
            : Localization.T("_Tắt khung rộng", "_Disable wide view");
        ToggleButton.Background = !ptActive ? PrimaryBg : ActiveBg;
        ToggleButton.BorderBrush = !ptActive ? PrimaryBorder : ActiveBorder;
        ToggleButton.Foreground = !ptActive ? Brush("#111419") : SegActiveText;
        ToggleButton.IsEnabled = !viewportBusy && !otherActive && (ptActive || canRestore);
        RestoreButton.IsEnabled = !viewportBusy && ptActive;

        if (pollTargetWindow && viewportChild == null && !viewportBusy)
        {
            var (mw, mh) = ViewportSession.DetectMonitorSize(hwnd, polledTarget);
            if (mw != ptMonitorW || mh != ptMonitorH)
                ApplyPresetLabels(mw, mh);
        }

        bool canEditSize = !viewportBusy && viewportChild == null;
        WidthInput.IsEnabled = canEditSize;
        HeightInput.IsEnabled = canEditSize;
        Preset64x9.IsEnabled = canEditSize;
        Preset16x3.IsEnabled = canEditSize;
        Preset32x9.IsEnabled = canEditSize;
    }

    void RefreshValorant()
    {
        bool valActive = displayChild != null && activeSessionOwner == ActiveSessionOwner.Valorant;
        bool otherActive = viewportChild != null || viewportBusy || (displayChild != null && !valActive);
        bool showConfirm = valActive && !displayConfirmed && !displayConfirmDialogOpen;
        ValConfirmBanner.Visibility = showConfirm ? Visibility.Visible : Visibility.Collapsed;
        if (showConfirm && displayConfirmDeadline != null)
        {
            int remaining = Math.Max(0, DisplayModeSession.ConfirmTimeoutSeconds - (int)displayConfirmDeadline.Elapsed.TotalSeconds);
            ValCountdownText.Text = Localization.T(
                $"Giữ cấu hình mới? Tự hoàn tác sau {remaining}s",
                $"Keep new display mode? Reverting in {remaining}s");
        }
        ValConfirmButton.IsEnabled = showConfirm && !displayBusy;
        ValRevertButton.IsEnabled = showConfirm && !displayBusy;

        string state, detail;
        Brush dot = DotMuted;
        if (displayBusy)
        {
            (state, detail) = (
                Localization.T("Đang xử lý…", "Working…"),
                Localization.T("Đang chuyển đổi và xác minh chế độ màn hình.", "Switching and verifying display mode."));
            dot = DotWarn;
        }
        else if (valActive && !displayConfirmed)
        {
            (state, detail) = (
                Localization.T($"Chờ xác nhận ({appliedValLabel})", $"Awaiting confirmation ({appliedValLabel})"),
                Localization.T("Bấm Giữ cấu hình trong 15 giây, nếu không màn hình sẽ tự hoàn tác.", "Click Keep changes within 15 seconds, or the display will revert automatically."));
            dot = DotWarn;
        }
        else if (valActive)
        {
            (state, detail) = (
                Localization.T($"Đang bật {appliedValLabel}", $"Active: {appliedValLabel}"),
                Localization.T($"Bấm Khôi phục hoặc {restoreBinding.CanonicalText} để trở về màn hình gốc.", $"Click Restore or press {restoreBinding.CanonicalText} to return to the original display."));
            dot = DotActive;
        }
        else if (otherActive)
        {
            (state, detail) = (
                Localization.T("Phiên khác đang bật", "Another session is active"),
                Localization.T("Hãy khôi phục phiên đang chạy trước khi đổi màn hình Valorant.", "Restore the active session before switching Valorant display mode."));
            dot = DotWarn;
        }
        else if (lastScan is not { Ok: true })
        {
            (state, detail) = (
                Localization.T("Không thể áp dụng", "Cannot apply"),
                Localization.TranslateKnownMessage(lastScan?.Error) ?? Localization.T("Hãy bấm Quét màn hình để kiểm tra.", "Click Scan displays to check."));
            dot = DotError;
        }
        else if (displayNoticeKind == DisplayNoticeKind.AutoRevertTimeout)
        {
            (state, detail) = (
                Localization.T("Đã tự hoàn tác về màn hình gốc", "Reverted to original display"),
                Localization.T("Hết thời gian xác nhận 15 giây; màn hình đã tự hoàn tác về cấu hình gốc.", "15-second confirmation timed out; display reverted to original mode."));
            dot = DotWarn;
        }
        else if (displayNoticeKind == DisplayNoticeKind.AutoRestoreOnExit)
        {
            (state, detail) = (
                Localization.T("Đã tự khôi phục sau khi Valorant thoát", "Auto-restored after Valorant exited"),
                Localization.T("Màn hình đã trở về cấu hình gốc.", "Display returned to original configuration."));
            dot = DotReady;
        }
        else if (displayNotice != null)
        {
            (state, detail) = (
                displayNoticeTitle ?? Localization.T("Đã tự hoàn tác về màn hình gốc", "Reverted to original display"),
                Localization.TranslateKnownMessage(displayNotice) ?? displayNotice);
            dot = displayNoticeTitle != null ? DotReady : DotWarn;
        }
        else
        {
            (state, detail) = (
                Localization.T("Sẵn sàng", "Ready"),
                Localization.T("Chọn độ phân giải 4:3 / 5:4 và Hz cao nhất rồi bấm Áp dụng.", "Pick a 4:3 / 5:4 resolution and highest Hz, then click Apply."));
            dot = DotReady;
        }

        if (displayError != null)
        {
            (state, detail) = (
                displayChild != null
                    ? Localization.T("Cần khôi phục màn hình", "Display restore needed")
                    : Localization.T("Cần kiểm tra", "Check required"),
                Localization.TranslateKnownMessage(displayError) ?? displayError);
            dot = DotError;
        }

        bool changed = ValStateText.Text != state || ValDetailText.Text != detail;
        ValStateText.Text = state;
        ValDetailText.Text = detail;
        ValDetailText.ToolTip = detail;
        ValStatusDot.Fill = dot;
        if (changed) UIElementAutomationPeer.CreatePeerForElement(ValDetailText)?.RaiseAutomationEvent(AutomationEvents.LiveRegionChanged);

        bool canSelect = !displayBusy && displayChild == null && lastScan is { Ok: true };
        ScanDisplayButton.IsEnabled = !displayBusy && displayChild == null;
        ValMonitorCombo.IsEnabled = canSelect && ValMonitorCombo.Items.Count >= 2;
        ValResCombo.IsEnabled = canSelect && ValResCombo.Items.Count > 0;
        ValHzCombo.IsEnabled = canSelect && ValHzCombo.Items.Count > 0;
        ValApplyButton.IsEnabled = canSelect && !otherActive && canRestore
            && ValResCombo.SelectedItem != null && ValHzCombo.SelectedItem != null;
        ValRestoreButton.IsEnabled = !displayBusy && valActive;

        ValCompareOrigRun.Text = origValWidth > 0 ? $"{origValWidth}×{origValHeight} · {origValHz} Hz" : "--";
        if (ValResCombo.SelectedItem is ResComboItem selRes && ValHzCombo.SelectedItem is HzComboItem selHz)
        {
            ValCompareTargetRun.Text = $"{selRes.Option.Width}×{selRes.Option.Height} · {selHz.Hz} Hz ({selRes.Option.AspectLabel})";
            ValPreviewBannerText.Text = origValWidth > 0
                ? $"{origValWidth}×{origValHeight} @ {origValHz}Hz → {selRes.Option.Width}×{selRes.Option.Height} @ {selHz.Hz}Hz"
                : $"{selRes.Option.Width}×{selRes.Option.Height} @ {selHz.Hz}Hz";
            ValStage1Sub.Text = origValWidth > 0 ? $"{origValWidth}×{origValHeight}" : "--";
            ValStage1Ratio.Text = origValWidth > 0 && origValHeight > 0 ? FormatAspect(origValWidth, origValHeight) : "16:9";
            ValStage2Ratio.Text = selRes.Option.AspectLabel;
            ValStage2Sub.Text = $"{selRes.Option.Width}×{selRes.Option.Height}";
            double targetRatio = (double)selRes.Option.Width / Math.Max(1, selRes.Option.Height);
            ValStage2Box.Width = Math.Clamp(54.0 * targetRatio / (16.0 / 9.0) * 1.35, 42.0, 84.0);
            ValMetricWinVal.Text = $"{selRes.Option.Width}×{selRes.Option.Height} @ {selHz.Hz}Hz";
        }
        else
        {
            ValCompareTargetRun.Text = "--";
            ValPreviewBannerText.Text = origValWidth > 0 ? $"{origValWidth}×{origValHeight} @ {origValHz}Hz" : "--";
            ValStage1Sub.Text = origValWidth > 0 ? $"{origValWidth}×{origValHeight}" : "--";
            ValStage2Ratio.Text = "--";
            ValStage2Sub.Text = "--";
            ValMetricWinVal.Text = "--";
        }
    }

    static string FormatAspect(int w, int h)
    {
        int a = w, b = h;
        while (b != 0) (a, b) = (b, a % b);
        return $"{w / a}:{h / a}";
    }

    readonly record struct HotkeyFooterState(
        HotkeyBinding Toggle, HotkeyBinding Restore, HotkeyBinding FrameHold, HotkeyBinding MiniMode,
        HotkeyBinding FocusMode, HotkeyBinding QuickCommand, HotkeyTarget Recording, bool English,
        bool CanToggle, bool CanRestore, bool CanMiniMode, bool CanFocusMode, bool CanQuickCommand, string? Warning);

    void RefreshHotkeyFooter()
    {
        var state = new HotkeyFooterState(
            toggleBinding, restoreBinding, frameHoldBinding, miniModeBinding, focusModeBinding, quickCommandBinding,
            recordingHotkey, Localization.IsEnglish, canToggle, canRestore, canMiniModeHotkey,
            canFocusModeHotkey, canQuickCommandHotkey, hotkeyValidationWarning);
        if (renderedHotkeyFooter == state) return;

        RenderHotkeyButton(EditToggleHotkeyButton, ToggleHotkeyContent, toggleBinding,
            recordingHotkey == HotkeyTarget.Toggle, canToggle, FooterToggleLabel.Text);
        RenderHotkeyButton(EditRestoreHotkeyButton, RestoreHotkeyContent, restoreBinding,
            recordingHotkey == HotkeyTarget.Restore, canRestore, FooterRestoreLabel.Text);
        RenderHotkeyButton(EditFrameHoldHotkeyButton, FrameHoldHotkeyContent, frameHoldBinding,
            recordingHotkey == HotkeyTarget.FrameHold, true, SettingsFrameHoldKeyLabel.Text);
        RenderHotkeyButton(EditMiniModeHotkeyButton, MiniModeHotkeyContent, miniModeBinding,
            recordingHotkey == HotkeyTarget.MiniMode, canMiniModeHotkey, SettingsMiniModeKeyLabel.Text);
        RenderHotkeyButton(EditFocusModeHotkeyButton, FocusModeHotkeyContent, focusModeBinding,
            recordingHotkey == HotkeyTarget.FocusMode, canFocusModeHotkey, SettingsFocusModeKeyLabel.Text);
        RenderHotkeyButton(EditQuickCommandHotkeyButton, QuickCommandHotkeyContent, quickCommandBinding,
            recordingHotkey == HotkeyTarget.QuickCommand, canQuickCommandHotkey, SettingsQuickCommandKeyLabel.Text);
        RenderFrameHoldKeycaps(FrameHoldKeycapPanel, frameHoldBinding, minKeyWidth: 22);
        RenderFrameHoldKeycaps(FrameHoldRestoreKeycaps, restoreBinding, minKeyWidth: 22);

        string? warning = hotkeyValidationWarning;
        if (warning == null)
        {
            if (!canRestore && !canToggle)
            {
                warning = Localization.T(
                    $"Phím tắt {toggleBinding.CanonicalText} và {restoreBinding.CanonicalText} đang bị ứng dụng khác dùng. Bấm vào phím tắt ở trên để đổi.",
                    $"Shortcuts {toggleBinding.CanonicalText} and {restoreBinding.CanonicalText} are in use by another app. Click a shortcut above to change it.");
            }
            else if (!canRestore)
            {
                warning = Localization.T(
                    $"Phím tắt khôi phục {restoreBinding.CanonicalText} đang bị ứng dụng khác dùng. Bấm vào phím tắt ở trên để đổi.",
                    $"Restore shortcut {restoreBinding.CanonicalText} is in use by another app. Click the shortcut above to change it.");
            }
            else if (!canToggle)
            {
                warning = Localization.T(
                    $"Phím tắt {toggleBinding.CanonicalText} đang bị ứng dụng khác dùng. Bạn vẫn dùng được nút bấm, hoặc bấm vào phím tắt ở trên để đổi.",
                    $"Shortcut {toggleBinding.CanonicalText} is in use by another app. UI buttons still work, or click the shortcut above to change it.");
            }
            else if (!canMiniModeHotkey)
            {
                warning = Localization.T(
                    $"Phím tắt Mini Mode {miniModeBinding.CanonicalText} đang bị ứng dụng khác dùng. Bấm vào phím tắt ở trên để đổi.",
                    $"Mini Mode shortcut {miniModeBinding.CanonicalText} is in use by another app. Click the shortcut above to change it.");
            }
            else if (!canFocusModeHotkey)
            {
                warning = Localization.T(
                    $"Phím tắt Chế độ tập trung {focusModeBinding.CanonicalText} đang bị ứng dụng khác dùng. Bấm vào phím tắt ở trên để đổi.",
                    $"Focus Mode shortcut {focusModeBinding.CanonicalText} is in use by another app. Click the shortcut above to change it.");
            }
            else if (!canQuickCommandHotkey)
            {
                warning = Localization.T(
                    $"Phím tắt Lệnh nhanh {quickCommandBinding.CanonicalText} đang bị ứng dụng khác dùng. Bấm vào phím tắt ở trên để đổi.",
                    $"Quick Command shortcut {quickCommandBinding.CanonicalText} is in use by another app. Click the shortcut above to change it.");
            }
        }

        if (warning != null)
        {
            HotkeyWarningText.Text = warning;
            HotkeyWarningBanner.Visibility = Visibility.Visible;
        }
        else
        {
            HotkeyWarningText.Text = "";
            HotkeyWarningBanner.Visibility = Visibility.Collapsed;
        }
        renderedHotkeyFooter = state;
    }

    static void RenderFrameHoldKeycaps(StackPanel container, HotkeyBinding binding, double minKeyWidth)
    {
        container.Children.Clear();
        string[] keycaps = binding.Keycaps;
        for (int i = 0; i < keycaps.Length; i++)
        {
            if (i > 0)
            {
                container.Children.Add(new TextBlock
                {
                    Text = "+",
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brush("#6B7485"),
                    VerticalAlignment = VerticalAlignment.Center,
                    Margin = new Thickness(3, 0, 3, 0)
                });
            }

            container.Children.Add(new Border
            {
                Background = Brush("#121720"),
                BorderBrush = Brush("#364152"),
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(6),
                MinWidth = minKeyWidth,
                MinHeight = 22,
                Padding = new Thickness(5, 2, 5, 2),
                VerticalAlignment = VerticalAlignment.Center,
                Child = new TextBlock
                {
                    Text = keycaps[i],
                    FontFamily = new FontFamily("Consolas"),
                    FontSize = 11.5,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = Brush("#E6ECF4"),
                    HorizontalAlignment = HorizontalAlignment.Center,
                    VerticalAlignment = VerticalAlignment.Center
                }
            });
        }
    }

    void RenderHotkeyButton(Button button, StackPanel container, HotkeyBinding binding, bool isRecording, bool isRegistered, string actionLabel)
    {
        container.Children.Clear();
        if (isRecording)
        {
            string prompt = recordingHotkey == HotkeyTarget.FrameHold
                ? Localization.T("Nhấn phím... (Esc)", "Press a key... (Esc)")
                : Localization.T("Nhấn tổ hợp phím... (Esc)", "Press shortcut... (Esc)");
            container.Children.Add(new Border
            {
                Background = HotkeyRecordBg,
                BorderBrush = HotkeyRecordBorder,
                BorderThickness = new Thickness(1),
                CornerRadius = new CornerRadius(4),
                Padding = new Thickness(7, 2, 7, 2),
                Child = new TextBlock
                {
                    Text = prompt,
                    FontSize = 11,
                    FontWeight = FontWeights.SemiBold,
                    Foreground = HotkeyRecordText
                }
            });
            button.BorderBrush = HotkeyRecordBorder;
            button.ToolTip = prompt;
            AutomationProperties.SetName(button, prompt);
            return;
        }

        var keycapStyle = (Style)FindResource("Keycap");
        var keycapTextStyle = (Style)FindResource("KeycapText");
        string[] keycaps = binding.Keycaps;
        for (int i = 0; i < keycaps.Length; i++)
        {
            var border = new Border
            {
                Style = keycapStyle,
                Child = new TextBlock { Style = keycapTextStyle, Text = keycaps[i] }
            };
            if (i == keycaps.Length - 1)
                border.Margin = new Thickness(0);
            if (!isRegistered)
                border.BorderBrush = HotkeyWarnBorder;
            container.Children.Add(border);
        }

        button.BorderBrush = isRegistered ? Brushes.Transparent : HotkeyWarnBorder;
        container.Children.Add(new TextBlock { Text = Localization.T("  Chỉnh sửa", "  Edit"), Foreground = Brushes.LightSteelBlue, VerticalAlignment = VerticalAlignment.Center });
        button.ToolTip = Localization.T("Bấm để đổi phím tắt", "Click to change shortcut");
        AutomationProperties.SetName(button, $"{binding.CanonicalText} — {actionLabel}");
    }

    void RefreshTray()
    {
        string toggleAction;
        if (viewportChild != null)
        {
            toggleAction = Localization.T("Tắt khung rộng", "Disable wide view");
            trayToggleItem.Enabled = !viewportBusy;
            trayRestoreItem.Enabled = !viewportBusy;
            trayIcon.Text = activeSessionOwner == ActiveSessionOwner.CustomBorderless
                ? Localization.T("PT ViewScale · Game khác đang bật", "PT ViewScale · Custom game active")
                : Localization.T("PT ViewScale · Khung rộng đang bật", "PT ViewScale · Wide view active");
        }
        else if (displayChild != null)
        {
            toggleAction = Localization.T("Khôi phục màn hình", "Restore display");
            trayToggleItem.Enabled = !displayBusy;
            trayRestoreItem.Enabled = !displayBusy;
            trayIcon.Text = activeSessionOwner == ActiveSessionOwner.CustomDisplay
                ? Localization.T("PT ViewScale · Màn hình game khác đang bật", "PT ViewScale · Custom display active")
                : Localization.T("PT ViewScale · Màn hình Valorant đang bật", "PT ViewScale · Valorant display active");
        }
        else
        {
            int tab = ModeTabs.SelectedIndex;
            if (tab == 1)
            {
                toggleAction = Localization.T("Áp dụng màn hình Valorant", "Apply Valorant display");
                trayToggleItem.Enabled = ValApplyButton.IsEnabled;
            }
            else if (tab == 2)
            {
                toggleAction = Localization.T("Áp dụng Game khác", "Apply Custom Game");
                trayToggleItem.Enabled = CustomApplyButton.IsEnabled;
            }
            else
            {
                toggleAction = Localization.T("Bật khung rộng", "Enable wide view");
                trayToggleItem.Enabled = ToggleButton.IsEnabled;
            }
            trayRestoreItem.Enabled = false;
            trayIcon.Text = "PT ViewScale";
        }
        trayToggleItem.Text = $"{toggleAction} ({toggleBinding.CanonicalText})";
        trayRestoreItem.Text = $"{Localization.T("Khôi phục", "Restore")} ({restoreBinding.CanonicalText})";
    }

    void RefreshFrameHoldConflict() => frameHoldSession.SetViewportConflict(
        viewportBusy || viewportChild != null || displayBusy || displayChild != null);

    void DropViewportChild()
    {
        HideBackdrop("viewport_stopped");
        if (viewportChild == null) return;
        try { viewportChild.StandardInput.Close(); }
        catch (IOException) { }
        viewportChild.Dispose();
        viewportChild = null;
        RefreshFrameHoldConflict();
        appliedPtLabel = null;
        appliedCustomLabel = null;
        activeCustomHwnd = 0;
        if (activeSessionOwner is ActiveSessionOwner.PlayTogether or ActiveSessionOwner.CustomBorderless)
        {
            activeSessionOwner = ActiveSessionOwner.None;
            activeCustomProcessName = null;
        }
    }

    void DropDisplayChild()
    {
        if (displayChild == null) return;
        try { displayChild.StandardInput.Close(); }
        catch (IOException) { }
        displayChild.Dispose();
        displayChild = null;
        RefreshFrameHoldConflict();
        displayConfirmed = false;
        displayConfirmDialogOpen = false;
        displayConfirmDeadline = null;
        activeValDeviceName = null;
        appliedValLabel = null;
        appliedValCompactLabel = null;
        if (activeSessionOwner is ActiveSessionOwner.Valorant or ActiveSessionOwner.CustomDisplay)
        {
            activeSessionOwner = ActiveSessionOwner.None;
            activeCustomProcessName = null;
        }
        ResetValorantWatch();
        ResetCustomProcessWatch();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        base.OnClosing(e);
        if (allowClose) return;
        if (!forceExit && MinimizeToTrayCheck.IsChecked == true)
        {
            e.Cancel = true;
            HideToTray();
            return;
        }
        frameHoldSession.SetEnabled(false);
        if (!viewportBusy && viewportChild == null && !displayBusy && displayChild == null) return;
        e.Cancel = true;
        closeAfterRestore = true;
        if (viewportBusy) viewportRestorePending = true;
        else if (viewportChild != null) _ = ChangeViewport(restoreOnly: true);
        if (displayBusy) displayRestorePending = true;
        else if (displayChild != null) _ = RestoreDisplayMode();
    }

    protected override void OnClosed(EventArgs e)
    {
        toastTimer.Stop();
        UI.WindowPlacementHelper.Save(this);
        timer.Stop();
        showWaitHandle?.Unregister(null);
        trayIcon.Visible = false;
        trayIcon.Dispose();
        trayMenu.Dispose();
        appIcon?.Dispose();
        if (canRestore) Native.UnregisterHotKey(hwnd, RestoreHotkey);
        if (canToggle) Native.UnregisterHotKey(hwnd, ToggleHotkey);
        DropViewportChild();
        DropDisplayChild();
        frameHoldSession.Dispose();
        DisposeV14();
        DisposeV15();
        DisposeV16();
        AppLogger.Info("Exiting PT ViewScale");
        base.OnClosed(e);
    }
}
