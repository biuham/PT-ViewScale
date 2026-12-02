using System.Globalization;
using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Controls;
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

    sealed record InfoRowItem(string Label, string Value);

    sealed record EligibilityRowItem(
        string FeatureName,
        string StatusText,
        string ReasonText,
        Brush PillBackground,
        Brush PillBorder,
        Brush PillForeground);

    [DllImport("user32.dll")]
    static extern nint GetForegroundWindow();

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
        if (Width > work.Width) Width = Math.Max(MinWidth, work.Width - 16);
        if (Height > work.Height) Height = Math.Max(MinHeight, work.Height - 16);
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
        EligibilityHeaderLabel.Text = Localization.T("Khả năng sử dụng tính năng", "Feature Eligibility");
        RedactTitleCheckBox.Content = Localization.T("Ẩn tiêu đề cửa sổ khi xuất", "Redact window title");
        CopyDiagnosticsButton.Content = Localization.T("Sao chép chẩn đoán", "Copy Diagnostics");
        ExportTxtButton.Content = Localization.T("Xuất TXT", "Export TXT");
        ExportJsonButton.Content = Localization.T("Xuất JSON", "Export JSON");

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
            _selectedGameKind == DetectedGameKind.Unknown ? null : _selectedGameKind);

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
            GameSelectorCombo.ItemsSource = new GameChoiceItem[]
            {
                new(DetectedGameKind.PlayTogether, "Play Together"),
                new(DetectedGameKind.Valorant, "Valorant"),
                new(DetectedGameKind.CustomGame, Localization.T("Game tùy chỉnh", "Custom Game"))
            };
            GameSelectorCombo.SelectedItem = ((GameChoiceItem[])GameSelectorCombo.ItemsSource)
                .FirstOrDefault(x => x.Kind == currentKind);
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
            WindowSelectorCombo.SelectedItem = items.FirstOrDefault(i => i.Window.Hwnd == _targetHwnd);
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
        RefreshNow();
    }

    void WindowSelectorCombo_DropDownOpened(object? sender, EventArgs e) => PopulateWindowPicker();

    void WindowSelectorCombo_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (_isUpdatingUi || WindowSelectorCombo.SelectedItem is not WindowPickerItem item) return;
        _targetHwnd = item.Window.Hwnd;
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
            PickWindowButton.Content = Localization.T("Chọn nhanh", "Pick Window");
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
            TargetTitleText.Text = Localization.T("Chưa chọn cửa sổ hợp lệ", "No valid window selected");
            TargetMetaText.Text = s.Identity.Hwnd == 0
                ? Localization.T("Hãy chọn một cửa sổ từ danh sách hoặc nhấn Chọn nhanh.", "Select a window from the picker or click Pick Window.")
                : $"HWND: 0x{s.Identity.Hwnd:X} | {FeatureEligibilityService.GetLocalizedReason(s.InspectionErrorCode ?? "InvalidWindow")}";
        }
        else
        {
            TargetTitleText.Text = string.IsNullOrWhiteSpace(s.Identity.WindowTitle) ? "(Untitled)" : s.Identity.WindowTitle;
            TargetMetaText.Text = $"{s.Identity.ProcessName} | PID: {s.Identity.ProcessId} | HWND: 0x{s.Identity.Hwnd:X} | {s.Identity.DetectedGame}";
        }

        WindowModeBadgeText.Text = FeatureEligibilityService.GetLocalizedWindowMode(s.State.WindowMode);
        ForegroundBadgeText.Text = s.State.IsForeground
            ? Localization.T("Tiêu điểm: Có", "Foreground: Yes")
            : Localization.T("Tiêu điểm: Không", "Foreground: No");
        ForegroundBadgeText.Foreground = BrushFromHex(s.State.IsForeground ? "#65D4BC" : "#A0AAB7");

        FullscreenNoticeText.Visibility = s.State.IsFullscreenLikeUnknown ? Visibility.Visible : Visibility.Collapsed;
        FullscreenNoticeText.Text = s.State.IsFullscreenLikeUnknown
            ? Localization.T("Cửa sổ dạng toàn màn hình — chưa rõ chế độ.", "Fullscreen-like window — exact mode unknown.")
            : string.Empty;

        RenderInfoTabs(s, unknown);
        DrawGeometryPreview(s);
        RenderEligibility(eligibility);
    }

    void RenderInfoTabs(WindowSnapshot s, string? unknownLabel = null)
    {
        string unknown = unknownLabel ?? Localization.T("Không rõ", "Unknown");
        var rows = new List<InfoRowItem>();

        if (TabOverview.IsChecked == true)
        {
            rows.Add(new(Localization.T("Trạng thái cửa sổ", "Window Valid"), YesNo(s.Identity.IsWindowValid)));
            rows.Add(new(Localization.T("Chế độ cửa sổ", "Window Mode"), FeatureEligibilityService.GetLocalizedWindowMode(s.State.WindowMode)));
            rows.Add(new(Localization.T("Lớp cửa sổ", "Window Class"), string.IsNullOrEmpty(s.Identity.WindowClass) ? unknown : s.Identity.WindowClass));
            rows.Add(new(Localization.T("Quyền Admin", "Elevated"), s.Identity.IsElevated.HasValue ? YesNo(s.Identity.IsElevated.Value) : unknown));
            rows.Add(new(Localization.T("Thanh tiêu đề", "Title Bar"), s.State.HasCaption ? Localization.T("Có", "Available") : Localization.T("Không", "Missing")));
            rows.Add(new(Localization.T("Viền đổi cỡ", "Resize Border"), YesNo(s.State.HasResizeBorder)));
            rows.Add(new(Localization.T("Luôn trên cùng", "Topmost"), YesNo(s.State.IsTopmost)));
            rows.Add(new(Localization.T("Bị ẩn (Cloaked)", "Cloaked"), s.State.IsCloaked.HasValue ? YesNo(s.State.IsCloaked.Value) : unknown));
        }
        else if (TabGeometry.IsChecked == true)
        {
            rows.Add(new(Localization.T("Ngoài cửa sổ", "Outer Bounds"), FormatRect(s.Geometry.OuterBounds, unknown)));
            rows.Add(new(Localization.T("Khung hiển thị (DWM)", "Visible Frame"), s.Geometry.VisibleFrameBounds is { } vf ? FormatRect(vf, unknown) : unknown));
            rows.Add(new(Localization.T("Vùng nội dung (Screen)", "Client Screen"), FormatRect(s.Geometry.ClientScreenBounds, unknown)));
            rows.Add(new(Localization.T("Kích thước nội dung", "Client Size"), $"{s.Geometry.ClientWidth} × {s.Geometry.ClientHeight} px"));
            rows.Add(new(Localization.T("Tỷ lệ nội dung", "Client Aspect"), s.Geometry.ClientAspectRatio is { } ca ? ca.ToString("F3", CultureInfo.InvariantCulture) : unknown));
            rows.Add(new(Localization.T("Tỷ lệ cửa sổ", "Window Aspect"), s.Geometry.WindowAspectRatio is { } wa ? wa.ToString("F3", CultureInfo.InvariantCulture) : unknown));
        }
        else if (TabDisplay.IsChecked == true)
        {
            rows.Add(new(Localization.T("Tên hiển thị", "Display Name"), s.Monitor.DisplayName ?? unknown));
            rows.Add(new(Localization.T("Thiết bị", "Device"), s.Monitor.DeviceName ?? unknown));
            rows.Add(new(Localization.T("Màn hình chính", "Primary"), s.Monitor.IsPrimary.HasValue ? YesNo(s.Monitor.IsPrimary.Value) : unknown));
            rows.Add(new(Localization.T("Độ phân giải", "Resolution"), s.Monitor.ResolutionWidth is { } rw && s.Monitor.ResolutionHeight is { } rh ? $"{rw} × {rh}" : unknown));
            rows.Add(new(Localization.T("Tần số quét", "Refresh Rate"), s.Monitor.RefreshRateHz is { } hz ? $"{hz} Hz" : unknown));
            rows.Add(new("DPI / Scaling", s.Monitor.Dpi is { } dpi && s.Monitor.ScalingPercent is { } sc ? $"{dpi} ({sc}%)" : unknown));
            rows.Add(new(Localization.T("Vùng màn hình", "Monitor Bounds"), FormatRect(s.Monitor.MonitorBounds, unknown)));
            rows.Add(new(Localization.T("Vùng làm việc", "Working Area"), FormatRect(s.Monitor.WorkingArea, unknown)));
        }
        else if (TabCursor.IsChecked == true)
        {
            rows.Add(new(Localization.T("Trạng thái Focus Mode", "Focus Mode State"), s.Cursor.FocusModeState));
            rows.Add(new(Localization.T("Clip hiện tại", "Current Clip"), s.Cursor.CurrentClipRect is { } cc ? FormatRect(cc, unknown) : unknown));
            rows.Add(new(Localization.T("Clip mục tiêu", "Target Clip"), s.Cursor.TargetClipRect is { } tc ? FormatRect(tc, unknown) : Localization.T("Không có", "None")));
            rows.Add(new(Localization.T("Giới hạn hệ thống", "System Confinement"), YesNo(s.Cursor.SystemConfinementDetected)));
            rows.Add(new(Localization.T("Suy luận quyền giữ", "Ownership Inference"), s.Cursor.OwnershipInferenceCode));
            rows.Add(new(Localization.T("Màn hình ảo", "Virtual Desktop"), s.Cursor.VirtualDesktopBounds is { } vd ? FormatRect(vd, unknown) : unknown));
        }

        InfoRowsControl.ItemsSource = rows;
    }

    void RenderEligibility(IReadOnlyList<FeatureEligibilityItem> items)
    {
        var rows = items.Select(item =>
        {
            var (bg, border, fg) = item.Status switch
            {
                FeatureEligibilityStatus.Available or FeatureEligibilityStatus.Active => ("#142A27", "#2A6B5E", "#65D4BC"),
                FeatureEligibilityStatus.RequiresForeground or FeatureEligibilityStatus.RequiresMiniMode or FeatureEligibilityStatus.Suspended => ("#2B2316", "#6D5732", "#E0BD87"),
                _ => ("#281B20", "#5C333B", "#E58A8A")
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
        double cw = GeometryCanvas.ActualWidth;
        double ch = GeometryCanvas.ActualHeight;
        if (cw < 40 || ch < 40) return;

        var boundsList = new List<ScreenRect>();
        if (s.Cursor.VirtualDesktopBounds is { IsValid: true } vd) boundsList.Add(vd);
        if (s.Monitor.MonitorBounds.IsValid) boundsList.Add(s.Monitor.MonitorBounds);
        if (s.Geometry.OuterBounds.IsValid) boundsList.Add(s.Geometry.OuterBounds);

        if (boundsList.Count == 0) return;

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

        void DrawRect(ScreenRect r, string strokeHex, double thickness, string? fillHex = null, double[]? dash = null)
        {
            if (!r.IsValid) return;
            var rect = new Rectangle
            {
                Width = Math.Max(2, r.Width * scale),
                Height = Math.Max(2, r.Height * scale),
                Stroke = BrushFromHex(strokeHex),
                StrokeThickness = thickness,
                Fill = fillHex != null ? BrushFromHex(fillHex) : Brushes.Transparent
            };
            if (dash != null) rect.StrokeDashArray = new DoubleCollection(dash);
            Canvas.SetLeft(rect, offsetX + (r.Left - minX) * scale);
            Canvas.SetTop(rect, offsetY + (r.Top - minY) * scale);
            GeometryCanvas.Children.Add(rect);
        }

        if (s.Cursor.VirtualDesktopBounds is { IsValid: true } v)
            DrawRect(v, "#4B5B70", 1);
        DrawRect(s.Monitor.MonitorBounds, "#637893", 1.2);
        DrawRect(s.Monitor.WorkingArea, "#7D96B5", 1, null, [3, 3]);
        DrawRect(s.Geometry.OuterBounds, "#A8C5E5", 1.5);
        DrawRect(s.Geometry.ClientScreenBounds, "#65D4BC", 1.5, "#1A65D4BC");

        var clipToDraw = s.Cursor.TargetClipRect ?? (s.Cursor.SystemConfinementDetected ? s.Cursor.CurrentClipRect : null);
        if (clipToDraw is { IsValid: true } c)
            DrawRect(c, "#E0BD87", 1.5, null, [4, 2]);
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

    void ExportTxtButton_Click(object sender, RoutedEventArgs e) => ExportReport(isJson: false);
    void ExportJsonButton_Click(object sender, RoutedEventArgs e) => ExportReport(isJson: true);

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
