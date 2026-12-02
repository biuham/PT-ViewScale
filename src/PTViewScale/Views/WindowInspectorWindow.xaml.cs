using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Controls.Primitives;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Shapes;
using System.Windows.Threading;
using Microsoft.Win32;
using PTViewScale.WindowInspection;

namespace PTViewScale.Views;

public partial class WindowInspectorWindow : Window
{
    sealed record GameChoiceItem(DetectedGameKind Kind, string Label)
    {
        public override string ToString() => Label;
    }

    sealed record WindowPickerItem(CandidateWindow Window)
    {
        public override string ToString() =>
            $"{Window.Title} — {Window.ProcessName} ({Window.Width}×{Window.Height})";
    }

    sealed record InfoRowItem(
        string Label,
        string Value,
        FontFamily ValueFont,
        string? ToolTipText,
        bool HasToolTip,
        bool CanCopy,
        string CopyMenuHeader);

    sealed record EligibilityRowItem(
        string FeatureName,
        string StatusText,
        string ReasonText,
        Brush PillBackground,
        Brush PillBorder,
        Brush PillForeground);

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

    static readonly FontFamily UiFont = new("Segoe UI Variable Text, Segoe UI");
    static readonly FontFamily MonoFont = new("Cascadia Mono, Consolas");

    readonly IWindowInspectionService _inspectionService;
    readonly Func<(nint Hwnd, DetectedGameKind Kind)> _currentGameProvider;
    readonly Func<FeatureEligibilityContext> _contextProvider;
    readonly WindowEventMonitor _eventMonitor;
    readonly DispatcherTimer _liveFallbackTimer;
    readonly DispatcherTimer _pickTimer;

    nint _ownHwnd;
    nint _targetHwnd;
    DetectedGameKind _selectedGameKind = DetectedGameKind.Unknown;
    WindowSnapshot? _lastSnapshot;
    IReadOnlyList<FeatureEligibilityItem> _lastEligibility = [];
    bool _isUpdatingUi;
    DateTime _pickDeadlineUtc;

    internal WindowInspectorWindow(
        IWindowInspectionService inspectionService,
        Func<(nint Hwnd, DetectedGameKind Kind)> currentGameProvider,
        Func<FeatureEligibilityContext> contextProvider)
    {
        _inspectionService = inspectionService ?? throw new ArgumentNullException(nameof(inspectionService));
        _currentGameProvider = currentGameProvider ?? throw new ArgumentNullException(nameof(currentGameProvider));
        _contextProvider = contextProvider ?? throw new ArgumentNullException(nameof(contextProvider));

        InitializeComponent();

        _eventMonitor = new WindowEventMonitor(Dispatcher);
        _eventMonitor.TargetWindowChanged += (_, _) => RefreshNow();
        _eventMonitor.TargetDestroyed += (_, _) => RefreshNow();

        _liveFallbackTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(750)
        };
        _liveFallbackTimer.Tick += (_, _) => RefreshNow();

        _pickTimer = new DispatcherTimer(DispatcherPriority.Background, Dispatcher)
        {
            Interval = TimeSpan.FromMilliseconds(150)
        };
        _pickTimer.Tick += OnPickTimerTick;

        Loaded += OnLoaded;
        Closed += OnClosed;
    }

    void OnLoaded(object sender, RoutedEventArgs e)
    {
        _ownHwnd = new WindowInteropHelper(this).Handle;
        UI.WindowPlacementHelper.ApplyDarkTitleBar(this);
        ClampToWorkArea();

        var (hwnd, kind) = _currentGameProvider();
        _targetHwnd = hwnd;
        _selectedGameKind = kind;

        PopulateGameSelector();
        PopulateWindowPicker();
        ApplyLanguage();
        RefreshNow();
    }

    void OnClosed(object? sender, EventArgs e)
    {
        StopPicking();
        StopLiveMonitoring();
        _eventMonitor.Dispose();
    }

    void ClampToWorkArea()
    {
        var work = SystemParameters.WorkArea;
        if (work.Width <= 0 || work.Height <= 0) return;

        double maxW = Math.Max(320, work.Width - 16);
        double maxH = Math.Max(240, work.Height - 16);
        if (MinWidth > maxW) MinWidth = maxW;
        if (MinHeight > maxH) MinHeight = maxH;
        if (Width > work.Width) Width = Math.Max(MinWidth, maxW);
        if (Height > work.Height) Height = Math.Max(MinHeight, maxH);

        if (Left < work.Left || Left + Width > work.Right)
            Left = work.Left + Math.Max(0, (work.Width - Width) / 2);
        if (Top < work.Top || Top + Height > work.Bottom)
            Top = work.Top + Math.Max(0, (work.Height - Height) / 2);
    }

    public void ApplyLanguage()
    {
        Title = Localization.T("PT ViewScale — Phân tích cửa sổ", "PT ViewScale — Window Inspector");
        GameSelectorLabel.Text = Localization.T("Game hiện tại:", "Current Game:");
        WindowSelectorLabel.Text = Localization.T("Chọn cửa sổ:", "Select Window:");
        RefreshButton.Content = Localization.T("Làm mới", "Refresh");
        LiveMonitoringToggle.Content = Localization.T("Theo dõi trực tiếp", "Live Monitoring");
        PreviewHeaderLabel.Text = Localization.T("Sơ đồ kích thước và vị trí", "Window Geometry Preview");
        GeometryEmptyText.Text = Localization.T("Chọn cửa sổ để xem hình học", "Select a window to inspect its geometry");
        EligibilityHeaderLabel.Text = Localization.T("Khả năng sử dụng tính năng", "Feature Eligibility");
        EligibilityEmptyNoticeText.Text = Localization.T("Chọn cửa sổ game để kiểm tra mức tương thích tính năng.", "Select a game window to check feature compatibility.");
        RedactTitleCheckBox.Content = Localization.T("Ẩn tiêu đề cửa sổ khi xuất", "Redact window title");
        CopyDiagnosticsButton.Content = Localization.T("Sao chép chẩn đoán", "Copy Diagnostics");
        ExportReportButton.Content = Localization.T("Xuất báo cáo ▾", "Export Report ▾");
        ExportTxtMenuItem.Header = Localization.T("Xuất TXT (.txt)", "Export TXT (.txt)");
        ExportJsonMenuItem.Header = Localization.T("Xuất JSON (.json)", "Export JSON (.json)");

        TabOverview.Content = Localization.T("Tổng quan", "Overview");
        TabGeometry.Content = Localization.T("Kích thước", "Geometry");
        TabDisplay.Content = Localization.T("Màn hình & DPI", "Display & DPI");
        TabCursor.Content = Localization.T("Con trỏ chuột", "Cursor");

        LegendDesktopText.Text = Localization.T("Màn hình ảo", "Desktop");
        LegendMonitorText.Text = Localization.T("Màn hình", "Monitor");
        LegendWorkAreaText.Text = Localization.T("Vùng làm việc", "Work Area");
        LegendOuterText.Text = Localization.T("Ngoài cửa sổ", "Outer");
        LegendClientText.Text = Localization.T("Vùng nội dung", "Client");
        LegendClipText.Text = Localization.T("Vùng giới hạn", "Clip Rect");

        UpdatePickButtonText();
        PopulateGameSelector();
        if (_lastSnapshot != null) RenderSnapshot(_lastSnapshot, _lastEligibility);
    }

    public void RefreshNow()
    {
        var ctx = _contextProvider();
        var snapshot = _inspectionService.CaptureSnapshot(
            _targetHwnd,
            _targetHwnd == 0 && _selectedGameKind != DetectedGameKind.Unknown ? _selectedGameKind : null);

        if (snapshot.Identity.IsWindowValid &&
            snapshot.Identity.DetectedGame == DetectedGameKind.Unknown &&
            _selectedGameKind == DetectedGameKind.CustomGame)
        {
            snapshot = snapshot with
            {
                Identity = snapshot.Identity with { DetectedGame = DetectedGameKind.CustomGame }
            };
        }

        if (ctx.FocusModeTargetClipRect != null || !string.IsNullOrEmpty(ctx.FocusModeState))
        {
            var updatedCursor = snapshot.Cursor with
            {
                FocusModeState = string.IsNullOrWhiteSpace(ctx.FocusModeState) ? snapshot.Cursor.FocusModeState : ctx.FocusModeState,
                TargetClipRect = ctx.FocusModeTargetClipRect ?? snapshot.Cursor.TargetClipRect
            };
            snapshot = snapshot with { Cursor = updatedCursor };
        }

        var eligibility = FeatureEligibilityService.Evaluate(snapshot, ctx);
        _lastSnapshot = snapshot;
        _lastEligibility = eligibility;

        if (_eventMonitor.IsRunning)
            _eventMonitor.UpdateTarget(_targetHwnd);

        RenderSnapshot(snapshot, eligibility);
    }

    void PopulateGameSelector()
    {
        _isUpdatingUi = true;
        try
        {
            var currentKind = _selectedGameKind;
            var choices = new GameChoiceItem[]
            {
                new(DetectedGameKind.PlayTogether, "Play Together"),
                new(DetectedGameKind.Valorant, "Valorant"),
                new(DetectedGameKind.CustomGame, Localization.T("Game tùy chỉnh", "Custom Game"))
            };
            GameSelectorCombo.ItemsSource = choices;
            GameSelectorCombo.SelectedItem = choices.FirstOrDefault(x => x.Kind == currentKind);
        }
        finally
        {
            _isUpdatingUi = false;
        }
    }

    void PopulateWindowPicker()
    {
        _isUpdatingUi = true;
        try
        {
            var items = _inspectionService.ListSelectableWindows()
                .Where(w => w.Hwnd != _ownHwnd)
                .Select(w => new WindowPickerItem(w))
                .ToList();
            WindowSelectorCombo.ItemsSource = items;
            var selected = items.FirstOrDefault(i => i.Window.Hwnd == _targetHwnd);
            WindowSelectorCombo.SelectedItem = selected;
            WindowSelectorCombo.ToolTip = selected?.ToString();
        }
        finally
        {
            _isUpdatingUi = false;
        }
    }

    void GameSelectorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingUi || GameSelectorCombo.SelectedItem is not GameChoiceItem choice) return;
        _selectedGameKind = choice.Kind;
        var (hwnd, _) = _currentGameProvider();
        if (hwnd != 0 && hwnd != _ownHwnd)
            _targetHwnd = hwnd;
        PopulateWindowPicker();
        RefreshNow();
    }

    void WindowSelectorCombo_DropDownOpened(object? sender, EventArgs e) => PopulateWindowPicker();

    void WindowSelectorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingUi || WindowSelectorCombo.SelectedItem is not WindowPickerItem item) return;
        _targetHwnd = item.Window.Hwnd;
        WindowSelectorCombo.ToolTip = item.ToString();
        RefreshNow();
    }

    void PickWindowButton_Click(object sender, RoutedEventArgs e)
    {
        if (_pickTimer.IsEnabled)
        {
            StopPicking();
            return;
        }

        _pickDeadlineUtc = DateTime.UtcNow.AddSeconds(5);
        _pickTimer.Start();
        UpdatePickButtonText();
        FooterStatusText.Text = Localization.T(
            "Hãy nhấp vào cửa sổ game cần kiểm tra trong vòng 5 giây...",
            "Focus the target game window within 5 seconds...");
    }

    void OnPickTimerTick(object? sender, EventArgs e)
    {
        if (DateTime.UtcNow >= _pickDeadlineUtc)
        {
            StopPicking();
            FooterStatusText.Text = Localization.T("Hết thời gian chọn cửa sổ.", "Window pick timed out.");
            return;
        }

        nint fg = GetForegroundWindow();
        if (fg != 0 && fg != _ownHwnd)
        {
            _targetHwnd = fg;
            StopPicking();
            PopulateWindowPicker();
            RefreshNow();
            FooterStatusText.Text = Localization.T("Đã chọn cửa sổ đang hoạt động.", "Picked foreground window.");
            return;
        }

        UpdatePickButtonText();
    }

    void StopPicking()
    {
        _pickTimer.Stop();
        UpdatePickButtonText();
    }

    void UpdatePickButtonText()
    {
        if (_pickTimer.IsEnabled)
        {
            int remaining = Math.Max(1, (int)Math.Ceiling((_pickDeadlineUtc - DateTime.UtcNow).TotalSeconds));
            PickWindowButton.Content = Localization.T($"Đang chọn ({remaining}s)...", $"Picking ({remaining}s)...");
        }
        else
        {
            PickWindowButton.Content = Localization.T("Chọn cửa sổ", "Pick Window");
        }
    }

    void RefreshButton_Click(object sender, RoutedEventArgs e) => RefreshNow();

    void LiveMonitoringToggle_Changed(object sender, RoutedEventArgs e)
    {
        if (LiveMonitoringToggle.IsChecked == true)
        {
            _eventMonitor.Start(_targetHwnd);
            _liveFallbackTimer.Start();
        }
        else
        {
            StopLiveMonitoring();
        }

        if (_lastSnapshot != null)
            UpdateSnapshotStatusBadge(_lastSnapshot);
    }

    void StopLiveMonitoring()
    {
        _liveFallbackTimer.Stop();
        _eventMonitor.Stop();
    }

    void InfoTab_Checked(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot != null) RenderInfoTabs(_lastSnapshot);
    }

    void GeometryCanvas_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        if (_lastSnapshot != null) DrawGeometryPreview(_lastSnapshot);
    }

    void RenderSnapshot(WindowSnapshot s, IReadOnlyList<FeatureEligibilityItem> eligibility)
    {
        string unknown = Localization.T("Không rõ", "Unknown");
        if (!s.Identity.IsWindowValid)
        {
            TargetTitleText.Text = Localization.T("Chưa chọn cửa sổ", "No window selected");
            TargetTitleText.ToolTip = null;
            if (s.Identity.Hwnd == 0)
            {
                TargetMetaText.Text = Localization.T(
                    "Chọn một cửa sổ từ danh sách hoặc bấm Chọn cửa sổ.",
                    "Select a window from the picker or click Pick Window.");
                TargetMetaText.FontFamily = UiFont;
                TargetMetaText.ToolTip = null;
            }
            else
            {
                TargetMetaText.Text = $"HWND: 0x{s.Identity.Hwnd:X} | {FeatureEligibilityService.GetLocalizedReason(s.InspectionErrorCode ?? "InvalidWindow")}";
                TargetMetaText.FontFamily = MonoFont;
                TargetMetaText.ToolTip = TargetMetaText.Text;
            }

            WindowModeBadge.Visibility = Visibility.Collapsed;
            ForegroundBadge.Visibility = Visibility.Collapsed;
        }
        else
        {
            TargetTitleText.Text = string.IsNullOrWhiteSpace(s.Identity.WindowTitle)
                ? Localization.T("(Không có tiêu đề)", "(Untitled)")
                : s.Identity.WindowTitle;
            TargetTitleText.ToolTip = TargetTitleText.Text;
            TargetMetaText.Text = $"{s.Identity.ProcessName} | PID: {s.Identity.ProcessId} | HWND: 0x{s.Identity.Hwnd:X} | {FeatureEligibilityService.GetLocalizedGameKind(s.Identity.DetectedGame)}";
            TargetMetaText.FontFamily = MonoFont;
            TargetMetaText.ToolTip = TargetMetaText.Text;

            WindowModeBadge.Visibility = Visibility.Visible;
            WindowModeBadgeText.Text = FeatureEligibilityService.GetLocalizedWindowMode(s.State.WindowMode);

            ForegroundBadge.Visibility = Visibility.Visible;
            ForegroundBadgeText.Text = s.State.IsForeground
                ? Localization.T("Tiêu điểm: Có", "Foreground: Yes")
                : Localization.T("Tiêu điểm: Không", "Foreground: No");
            ForegroundBadgeText.Foreground = BrushFromHex(s.State.IsForeground ? "#65D4BC" : "#A0AAB7");
            ForegroundBadge.Background = BrushFromHex(s.State.IsForeground ? "#142A27" : "#1E2733");
            ForegroundBadge.BorderBrush = BrushFromHex(s.State.IsForeground ? "#2A6B5E" : "#293442");
        }

        UpdateSnapshotStatusBadge(s);

        FullscreenNoticeText.Visibility = s.Identity.IsWindowValid && s.State.IsFullscreenLikeUnknown
            ? Visibility.Visible
            : Visibility.Collapsed;
        FullscreenNoticeText.Text = s.Identity.IsWindowValid && s.State.IsFullscreenLikeUnknown
            ? Localization.T("Cửa sổ dạng toàn màn hình — chưa rõ chế độ.", "Fullscreen-like window — exact mode unknown.")
            : string.Empty;

        RenderInfoTabs(s, unknown);
        DrawGeometryPreview(s);
        RenderEligibility(s, eligibility);
    }

    void UpdateSnapshotStatusBadge(WindowSnapshot s)
    {
        bool isLive = LiveMonitoringToggle.IsChecked == true;
        string modeLabel = isLive
            ? Localization.T("Trực tiếp", "Live")
            : Localization.T("Ảnh chụp", "Snapshot");
        string timeText = s.TimestampUtc.ToLocalTime().ToString("HH:mm:ss", CultureInfo.InvariantCulture);
        SnapshotStatusText.Text = $"{modeLabel} · {timeText}";
        SnapshotStatusDot.Fill = BrushFromHex(isLive ? "#65D4BC" : "#A8C5E5");
        SnapshotStatusText.Foreground = BrushFromHex(isLive ? "#65D4BC" : "#A0AAB7");
    }

    void RenderInfoTabs(WindowSnapshot s, string? unknownLabel = null)
    {
        string unknown = unknownLabel ?? Localization.T("Không rõ", "Unknown");
        string copyHeader = Localization.T("Sao chép giá trị", "Copy value");
        const string dash = "—";
        bool valid = s.Identity.IsWindowValid;
        var rows = new List<InfoRowItem>();

        void AddRow(string label, string value, FontFamily font)
        {
            bool meaningful = !string.IsNullOrWhiteSpace(value) && value != dash;
            rows.Add(new InfoRowItem(label, value, font, meaningful ? value : null, meaningful, meaningful, copyHeader));
        }

        if (TabOverview.IsChecked == true)
        {
            AddRow(Localization.T("Trạng thái cửa sổ", "Window Valid"), YesNo(valid), UiFont);
            AddRow(Localization.T("Chế độ cửa sổ", "Window Mode"), valid ? FeatureEligibilityService.GetLocalizedWindowMode(s.State.WindowMode) : dash, UiFont);
            AddRow(Localization.T("Lớp cửa sổ", "Window Class"), valid && !string.IsNullOrEmpty(s.Identity.WindowClass) ? s.Identity.WindowClass : dash, valid && !string.IsNullOrEmpty(s.Identity.WindowClass) ? MonoFont : UiFont);
            AddRow(Localization.T("Quyền Admin", "Elevated"), valid ? (s.Identity.IsElevated.HasValue ? YesNo(s.Identity.IsElevated.Value) : unknown) : dash, UiFont);
            AddRow(Localization.T("Thanh tiêu đề", "Title Bar"), valid ? (s.State.HasCaption ? Localization.T("Có", "Available") : Localization.T("Không", "Missing")) : dash, UiFont);
            AddRow(Localization.T("Viền đổi cỡ", "Resize Border"), valid ? YesNo(s.State.HasResizeBorder) : dash, UiFont);
            AddRow(Localization.T("Luôn trên cùng", "Topmost"), valid ? YesNo(s.State.IsTopmost) : dash, UiFont);
            AddRow(Localization.T("Bị ẩn (Cloaked)", "Cloaked"), valid ? (s.State.IsCloaked.HasValue ? YesNo(s.State.IsCloaked.Value) : unknown) : dash, UiFont);
        }
        else if (TabGeometry.IsChecked == true)
        {
            AddRow(Localization.T("Ngoài cửa sổ", "Outer Bounds"), valid ? FormatRect(s.Geometry.OuterBounds, unknown) : dash, valid && s.Geometry.OuterBounds.IsValid ? MonoFont : UiFont);
            AddRow(Localization.T("Khung hiển thị (DWM)", "Visible Frame"), valid && s.Geometry.VisibleFrameBounds is { } vf ? FormatRect(vf, unknown) : dash, valid && s.Geometry.VisibleFrameBounds is { IsValid: true } ? MonoFont : UiFont);
            AddRow(Localization.T("Vùng nội dung (Screen)", "Client Screen"), valid ? FormatRect(s.Geometry.ClientScreenBounds, unknown) : dash, valid && s.Geometry.ClientScreenBounds.IsValid ? MonoFont : UiFont);
            AddRow(Localization.T("Kích thước nội dung", "Client Size"), valid ? $"{s.Geometry.ClientWidth} × {s.Geometry.ClientHeight} px" : dash, valid ? MonoFont : UiFont);
            AddRow(Localization.T("Tỷ lệ nội dung", "Client Aspect"), valid && s.Geometry.ClientAspectRatio is { } ca ? ca.ToString("F3", CultureInfo.InvariantCulture) : dash, valid && s.Geometry.ClientAspectRatio.HasValue ? MonoFont : UiFont);
            AddRow(Localization.T("Tỷ lệ cửa sổ", "Window Aspect"), valid && s.Geometry.WindowAspectRatio is { } wa ? wa.ToString("F3", CultureInfo.InvariantCulture) : dash, valid && s.Geometry.WindowAspectRatio.HasValue ? MonoFont : UiFont);
        }
        else if (TabDisplay.IsChecked == true)
        {
            AddRow(Localization.T("Tên hiển thị", "Display Name"), valid ? (s.Monitor.DisplayName ?? unknown) : dash, UiFont);
            AddRow(Localization.T("Thiết bị", "Device"), valid && !string.IsNullOrEmpty(s.Monitor.DeviceName) ? s.Monitor.DeviceName : dash, valid && !string.IsNullOrEmpty(s.Monitor.DeviceName) ? MonoFont : UiFont);
            AddRow(Localization.T("Màn hình chính", "Primary"), valid ? (s.Monitor.IsPrimary.HasValue ? YesNo(s.Monitor.IsPrimary.Value) : unknown) : dash, UiFont);
            AddRow(Localization.T("Độ phân giải", "Resolution"), valid && s.Monitor.ResolutionWidth is { } rw && s.Monitor.ResolutionHeight is { } rh ? $"{rw} × {rh}" : dash, valid && s.Monitor.ResolutionWidth.HasValue ? MonoFont : UiFont);
            AddRow(Localization.T("Tần số quét", "Refresh Rate"), valid && s.Monitor.RefreshRateHz is { } hz ? $"{hz} Hz" : dash, valid && s.Monitor.RefreshRateHz.HasValue ? MonoFont : UiFont);
            AddRow("DPI / Scaling", valid && s.Monitor.Dpi is { } dpi && s.Monitor.ScalingPercent is { } sc ? $"{dpi} ({sc}%)" : dash, valid && s.Monitor.Dpi.HasValue ? MonoFont : UiFont);
            AddRow(Localization.T("Vùng màn hình", "Monitor Bounds"), valid ? FormatRect(s.Monitor.MonitorBounds, unknown) : dash, valid && s.Monitor.MonitorBounds.IsValid ? MonoFont : UiFont);
            AddRow(Localization.T("Vùng làm việc", "Working Area"), valid ? FormatRect(s.Monitor.WorkingArea, unknown) : dash, valid && s.Monitor.WorkingArea.IsValid ? MonoFont : UiFont);
        }
        else if (TabCursor.IsChecked == true)
        {
            AddRow(Localization.T("Trạng thái Focus Mode", "Focus Mode State"), FeatureEligibilityService.GetLocalizedFocusModeState(s.Cursor.FocusModeState), UiFont);
            AddRow(Localization.T("Clip hiện tại", "Current Clip"), s.Cursor.CurrentClipRect is { } cc ? FormatRect(cc, unknown) : dash, s.Cursor.CurrentClipRect is { IsValid: true } ? MonoFont : UiFont);
            AddRow(Localization.T("Clip mục tiêu", "Target Clip"), s.Cursor.TargetClipRect is { } tc ? FormatRect(tc, unknown) : Localization.T("Không có", "None"), s.Cursor.TargetClipRect is { IsValid: true } ? MonoFont : UiFont);
            AddRow(Localization.T("Giới hạn hệ thống", "System Confinement"), YesNo(s.Cursor.SystemConfinementDetected), UiFont);
            AddRow(Localization.T("Suy luận quyền giữ", "Ownership Inference"), FeatureEligibilityService.GetLocalizedOwnershipInference(s.Cursor.OwnershipInferenceCode), UiFont);
            AddRow(Localization.T("Màn hình ảo", "Virtual Desktop"), s.Cursor.VirtualDesktopBounds is { } vd ? FormatRect(vd, unknown) : dash, s.Cursor.VirtualDesktopBounds is { IsValid: true } ? MonoFont : UiFont);
        }

        InfoRowsControl.ItemsSource = rows;
    }

    void CopyInfoValueMenuItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is MenuItem { Tag: string value } && !string.IsNullOrWhiteSpace(value) && value != "—")
        {
            Clipboard.SetText(value);
            FooterStatusText.Text = Localization.T("Đã sao chép giá trị vào clipboard.", "Value copied to clipboard.");
        }
    }

    void RenderEligibility(WindowSnapshot s, IReadOnlyList<FeatureEligibilityItem> items)
    {
        if (!s.Identity.IsWindowValid)
        {
            EligibilityEmptyNotice.Visibility = Visibility.Visible;
            EligibilityEmptyNoticeText.Text = s.Identity.Hwnd == 0
                ? Localization.T("Chọn cửa sổ game để kiểm tra mức tương thích tính năng.", "Select a game window to check feature compatibility.")
                : FeatureEligibilityService.GetLocalizedReason(s.InspectionErrorCode ?? "InvalidWindow");

            string notEvaluated = FeatureEligibilityService.GetLocalizedNotEvaluatedStatus();
            var neutralBg = BrushFromHex("#202936");
            var neutralBorder = BrushFromHex("#293442");
            var neutralFg = BrushFromHex("#A0AAB7");

            EligibilityListControl.ItemsSource = items.Select(item => new EligibilityRowItem(
                FeatureEligibilityService.GetLocalizedFeatureName(item.FeatureKey),
                notEvaluated,
                "—",
                neutralBg,
                neutralBorder,
                neutralFg)).ToList();
            return;
        }

        EligibilityEmptyNotice.Visibility = Visibility.Collapsed;

        var rows = items.Select(item =>
        {
            var (bg, border, fg) = item.Status switch
            {
                FeatureEligibilityStatus.Available or FeatureEligibilityStatus.Active => ("#142A27", "#2A6B5E", "#65D4BC"),
                FeatureEligibilityStatus.RequiresForeground or FeatureEligibilityStatus.RequiresMiniMode or FeatureEligibilityStatus.Suspended => ("#2B2316", "#6D5732", "#E0BD87"),
                FeatureEligibilityStatus.Unsupported => ("#202936", "#293442", "#A0AAB7"),
                FeatureEligibilityStatus.Unavailable when item.ReasonCode is "InvalidClientBounds" or "ProcessLookupFailed" or "InvalidWindow" => ("#2B181C", "#6B2D35", "#F87171"),
                FeatureEligibilityStatus.Unavailable when item.ReasonCode is "DisplayModeTransition" or "FrameHoldActive" or "CursorAlreadyConfined" => ("#2B2316", "#6D5732", "#E0BD87"),
                _ => ("#202936", "#293442", "#A0AAB7")
            };

            return new EligibilityRowItem(
                FeatureEligibilityService.GetLocalizedFeatureName(item.FeatureKey),
                FeatureEligibilityService.GetLocalizedStatus(item.Status),
                FeatureEligibilityService.GetLocalizedReason(item.ReasonCode),
                BrushFromHex(bg),
                BrushFromHex(border),
                BrushFromHex(fg));
        }).ToList();

        EligibilityListControl.ItemsSource = rows;
    }

    void DrawGeometryPreview(WindowSnapshot s)
    {
        GeometryCanvas.Children.Clear();

        if (!s.Identity.IsWindowValid)
        {
            GeometryEmptyState.Visibility = Visibility.Visible;
            GeometryLegendPanel.Opacity = 0.45;
            GeometrySummaryStrip.Visibility = Visibility.Collapsed;
            GeometrySummaryText.Text = string.Empty;
            GeometrySummaryStrip.ToolTip = null;
            return;
        }

        GeometryEmptyState.Visibility = Visibility.Collapsed;
        GeometryLegendPanel.Opacity = 1.0;

        int? dispW = s.Monitor.ResolutionWidth ?? (s.Monitor.MonitorBounds.IsValid ? s.Monitor.MonitorBounds.Width : null);
        int? dispH = s.Monitor.ResolutionHeight ?? (s.Monitor.MonitorBounds.IsValid ? s.Monitor.MonitorBounds.Height : null);
        string? displayLabel = dispW is { } dw && dispH is { } dh
            ? Localization.T($"Màn hình: {dw} × {dh}", $"Display: {dw} × {dh}")
            : null;

        bool hasClient = s.Geometry.ClientScreenBounds.IsValid && s.Geometry.ClientWidth > 0 && s.Geometry.ClientHeight > 0;
        string? clientSizeLabel = hasClient
            ? Localization.T($"Nội dung: {s.Geometry.ClientWidth} × {s.Geometry.ClientHeight}", $"Client: {s.Geometry.ClientWidth} × {s.Geometry.ClientHeight}")
            : null;
        string? clientPosLabel = hasClient
            ? Localization.T($"Vị trí: X {s.Geometry.ClientScreenBounds.Left}, Y {s.Geometry.ClientScreenBounds.Top}", $"Position: X {s.Geometry.ClientScreenBounds.Left}, Y {s.Geometry.ClientScreenBounds.Top}")
            : null;
        string? clientPosShort = hasClient
            ? Localization.T($"Vị trí: {s.Geometry.ClientScreenBounds.Left}, {s.Geometry.ClientScreenBounds.Top}", $"Pos: {s.Geometry.ClientScreenBounds.Left}, {s.Geometry.ClientScreenBounds.Top}")
            : null;

        var clipToDraw = s.Cursor.TargetClipRect ?? (s.Cursor.SystemConfinementDetected ? s.Cursor.CurrentClipRect : null);
        string? clipLabel = clipToDraw is { IsValid: true } activeClip
            ? Localization.T($"Giới hạn: {activeClip.Width} × {activeClip.Height}", $"Clip: {activeClip.Width} × {activeClip.Height}")
            : null;

        var summaryParts = new List<string>();
        if (displayLabel != null) summaryParts.Add(displayLabel);
        if (clientSizeLabel != null) summaryParts.Add(clientSizeLabel);
        if (clientPosShort != null) summaryParts.Add(clientPosShort);
        if (clipLabel != null) summaryParts.Add(clipLabel);
        string summaryText = string.Join(" · ", summaryParts);

        double cw = GeometryCanvas.ActualWidth;
        double ch = GeometryCanvas.ActualHeight;
        if (cw < 40 || ch < 40)
        {
            SetGeometrySummaryStrip(summaryParts.Count > 0, summaryText);
            return;
        }

        var boundsList = new List<ScreenRect>();
        if (s.Cursor.VirtualDesktopBounds is { IsValid: true } vd) boundsList.Add(vd);
        if (s.Monitor.MonitorBounds.IsValid) boundsList.Add(s.Monitor.MonitorBounds);
        if (s.Geometry.OuterBounds.IsValid) boundsList.Add(s.Geometry.OuterBounds);

        if (boundsList.Count == 0)
        {
            SetGeometrySummaryStrip(summaryParts.Count > 0, summaryText);
            return;
        }

        int minX = boundsList.Min(r => r.Left);
        int minY = boundsList.Min(r => r.Top);
        int maxX = boundsList.Max(r => r.Right);
        int maxY = boundsList.Max(r => r.Bottom);
        double totalW = Math.Max(1, maxX - minX);
        double totalH = Math.Max(1, maxY - minY);

        const double pad = 14;
        double scale = Math.Min((cw - pad * 2) / totalW, (ch - pad * 2) / totalH);
        double offsetX = (cw - totalW * scale) / 2.0;
        double offsetY = (ch - totalH * scale) / 2.0;

        Rect ToCanvasRect(ScreenRect r) => new(
            offsetX + (r.Left - minX) * scale,
            offsetY + (r.Top - minY) * scale,
            Math.Max(2, r.Width * scale),
            Math.Max(2, r.Height * scale));

        void DrawRect(ScreenRect r, string strokeHex, double thickness, string? fillHex = null, double[]? dash = null)
        {
            if (!r.IsValid) return;
            var cr = ToCanvasRect(r);
            var rect = new Rectangle
            {
                Width = cr.Width,
                Height = cr.Height,
                Stroke = BrushFromHex(strokeHex),
                StrokeThickness = thickness,
                Fill = fillHex != null ? BrushFromHex(fillHex) : Brushes.Transparent
            };
            if (dash != null) rect.StrokeDashArray = new DoubleCollection(dash);
            Canvas.SetLeft(rect, cr.Left);
            Canvas.SetTop(rect, cr.Top);
            GeometryCanvas.Children.Add(rect);
        }

        if (s.Cursor.VirtualDesktopBounds is { IsValid: true } v)
            DrawRect(v, "#4B5B70", 1);
        DrawRect(s.Monitor.MonitorBounds, "#637893", 1.2);
        DrawRect(s.Monitor.WorkingArea, "#7D96B5", 1, null, [3, 3]);
        DrawRect(s.Geometry.OuterBounds, "#A8C5E5", 1.5);
        DrawRect(s.Geometry.ClientScreenBounds, "#65D4BC", 1.5, "#1A65D4BC");

        if (clipToDraw is { IsValid: true } c)
            DrawRect(c, "#E0BD87", 1.5, null, [4, 2]);

        var placedLabelRects = new List<Rect>();
        bool anyLabelOmitted = false;

        Border MakeLabelBadge(string line1, string fg1Hex, string? line2 = null, string? fg2Hex = null, TextAlignment align = TextAlignment.Left)
        {
            var panel = new StackPanel();
            panel.Children.Add(new TextBlock
            {
                Text = line1,
                FontFamily = MonoFont,
                FontSize = 10.5,
                FontWeight = FontWeights.SemiBold,
                Foreground = BrushFromHex(fg1Hex),
                TextAlignment = align
            });
            if (!string.IsNullOrEmpty(line2))
            {
                panel.Children.Add(new TextBlock
                {
                    Text = line2,
                    FontFamily = MonoFont,
                    FontSize = 10,
                    Foreground = BrushFromHex(fg2Hex ?? fg1Hex),
                    TextAlignment = align,
                    Margin = new Thickness(0, 1, 0, 0)
                });
            }

            var badge = new Border
            {
                Background = BrushFromHex("#CC0D1014"),
                CornerRadius = new CornerRadius(3),
                Padding = new Thickness(5, 2, 5, 2),
                IsHitTestVisible = false,
                Child = panel
            };
            badge.Measure(new Size(double.PositiveInfinity, double.PositiveInfinity));
            return badge;
        }

        bool TryPlaceBadge(Border badge, double x, double y)
        {
            var size = badge.DesiredSize;
            if (x < 2 || y < 2 || x + size.Width > cw - 2 || y + size.Height > ch - 2)
                return false;

            var candidate = new Rect(x, y, size.Width, size.Height);
            if (placedLabelRects.Any(r => r.IntersectsWith(candidate)))
                return false;

            Canvas.SetLeft(badge, x);
            Canvas.SetTop(badge, y);
            GeometryCanvas.Children.Add(badge);
            placedLabelRects.Add(candidate);
            return true;
        }

        if (hasClient && clientSizeLabel != null && clientPosLabel != null)
        {
            var clientCanvasRect = ToCanvasRect(s.Geometry.ClientScreenBounds);
            var clientBadge = MakeLabelBadge(clientSizeLabel, "#65D4BC", clientPosLabel, "#A8C5E5", TextAlignment.Center);
            var sz = clientBadge.DesiredSize;
            bool fitsInsideClient = clientCanvasRect.Width >= sz.Width + 12 && clientCanvasRect.Height >= sz.Height + 10;
            if (!fitsInsideClient || !TryPlaceBadge(
                    clientBadge,
                    clientCanvasRect.Left + (clientCanvasRect.Width - sz.Width) / 2.0,
                    clientCanvasRect.Top + (clientCanvasRect.Height - sz.Height) / 2.0))
            {
                anyLabelOmitted = true;
            }
        }

        if (displayLabel != null && s.Monitor.MonitorBounds.IsValid)
        {
            var monCanvasRect = ToCanvasRect(s.Monitor.MonitorBounds);
            var monBadge = MakeLabelBadge(displayLabel, "#A0AAB7");
            var sz = monBadge.DesiredSize;
            bool fitsInsideMon = monCanvasRect.Width >= sz.Width + 12 && monCanvasRect.Height >= sz.Height + 8;
            bool placed = fitsInsideMon && TryPlaceBadge(monBadge, monCanvasRect.Left + 6, monCanvasRect.Top + 4);
            if (!placed)
                placed = TryPlaceBadge(monBadge, monCanvasRect.Left + 2, monCanvasRect.Top - sz.Height - 2);
            if (!placed)
                anyLabelOmitted = true;
        }

        if (clipLabel != null && clipToDraw is { IsValid: true } activeClipRect)
        {
            var clipCanvasRect = ToCanvasRect(activeClipRect);
            var clipBadge = MakeLabelBadge(clipLabel, "#E0BD87");
            var sz = clipBadge.DesiredSize;
            bool fitsInsideClip = clipCanvasRect.Width >= sz.Width + 12 && clipCanvasRect.Height >= sz.Height + 8;
            bool placed = fitsInsideClip && (
                TryPlaceBadge(clipBadge, clipCanvasRect.Right - sz.Width - 6, clipCanvasRect.Bottom - sz.Height - 4) ||
                TryPlaceBadge(clipBadge, clipCanvasRect.Right - sz.Width - 6, clipCanvasRect.Top + 4));
            if (!placed)
                anyLabelOmitted = true;
        }

        SetGeometrySummaryStrip(anyLabelOmitted && summaryParts.Count > 0, summaryText);
    }

    void SetGeometrySummaryStrip(bool visible, string summaryText)
    {
        if (visible)
        {
            GeometrySummaryText.Text = summaryText;
            GeometrySummaryStrip.ToolTip = summaryText;
            GeometrySummaryStrip.Visibility = Visibility.Visible;
        }
        else
        {
            GeometrySummaryStrip.Visibility = Visibility.Collapsed;
            GeometrySummaryText.Text = string.Empty;
            GeometrySummaryStrip.ToolTip = null;
        }
    }

    void CopyDiagnosticsButton_Click(object sender, RoutedEventArgs e)
    {
        if (_lastSnapshot == null) return;
        string report = InspectorDiagnosticsExporter.BuildTextReport(
            _lastSnapshot,
            _lastEligibility,
            RedactTitleCheckBox.IsChecked == true);
        Clipboard.SetText(report);
        FooterStatusText.Text = Localization.T("Đã sao chép chẩn đoán vào clipboard.", "Diagnostics copied to clipboard.");
    }

    void ExportReportButton_Click(object sender, RoutedEventArgs e)
    {
        if (ExportReportButton.ContextMenu is not { } menu) return;
        menu.PlacementTarget = ExportReportButton;
        menu.Placement = PlacementMode.Top;
        menu.IsOpen = true;
    }

    void ExportTxtMenuItem_Click(object sender, RoutedEventArgs e) => ExportReport(isJson: false);
    void ExportJsonMenuItem_Click(object sender, RoutedEventArgs e) => ExportReport(isJson: true);

    void ExportReport(bool isJson)
    {
        if (_lastSnapshot == null) return;
        bool redact = RedactTitleCheckBox.IsChecked == true;
        string content = isJson
            ? InspectorDiagnosticsExporter.BuildJsonReport(_lastSnapshot, _lastEligibility, redact)
            : InspectorDiagnosticsExporter.BuildTextReport(_lastSnapshot, _lastEligibility, redact);

        var dialog = new SaveFileDialog
        {
            Filter = isJson ? "JSON Files (*.json)|*.json" : "Text Files (*.txt)|*.txt",
            DefaultExt = isJson ? ".json" : ".txt",
            FileName = $"ptviewscale-inspector-{DateTime.Now:yyyyMMdd-HHmmss}.{(isJson ? "json" : "txt")}"
        };

        if (dialog.ShowDialog(this) != true) return;
        File.WriteAllText(dialog.FileName, content);
        FooterStatusText.Text = Localization.T("Đã xuất báo cáo chẩn đoán.", "Diagnostics report exported.");
    }

    static string FormatRect(ScreenRect r, string unknown) =>
        r.IsValid ? $"({r.Left}, {r.Top}) {r.Width}×{r.Height}" : unknown;

    static string YesNo(bool value) =>
        value ? Localization.T("Có", "Yes") : Localization.T("Không", "No");

    static SolidColorBrush BrushFromHex(string hex) =>
        (SolidColorBrush)new BrushConverter().ConvertFromString(hex)!;
}
