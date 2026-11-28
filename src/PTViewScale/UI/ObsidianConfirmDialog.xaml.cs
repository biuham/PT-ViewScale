using System.Diagnostics;
using System.Text.RegularExpressions;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;
using System.Windows.Automation;

namespace PTViewScale.UI;

public partial class ObsidianConfirmDialog : Window
{
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly int totalSeconds;
    private readonly bool hasCountdown;

    public ObsidianConfirmDialog(string summary, bool vietnamese = false, int timeoutSeconds = 15)
    {
        hasCountdown = true;
        totalSeconds = Math.Max(3, timeoutSeconds);
        CheckParsing();
        InitializeComponent();
        Heading.Text = vietnamese ? "Xác nhận thiết lập" : "Confirm display settings";
        Subtitle.Text = vietnamese ? "Đã áp dụng độ phân giải mới cho màn hình." : "New display resolution has been applied.";
        UnitText.Text = vietnamese ? "giây" : "sec";
        ResolutionLabel.Text = vietnamese ? "Độ phân giải" : "Resolution";
        RefreshLabel.Text = vietnamese ? "Tần số quét" : "Refresh rate";
        ModeLabel.Text = vietnamese ? "Chế độ" : "Mode";
        var (resolution, refresh, mode) = ParseSummary(summary);
        ResolutionValue.Text = resolution;
        RefreshValue.Text = refresh;
        ModeValue.Text = mode;
        Notice.Text = vietnamese
            ? $"Giữ thiết lập này để tiếp tục sử dụng. Nếu không có thao tác, hệ thống sẽ tự động hoàn tác sau {totalSeconds} giây."
            : $"Keep these settings to continue. If you do nothing, the system will automatically revert after {totalSeconds} seconds.";
        Keep.Content = vietnamese ? "✓ Giữ thiết lập" : "✓ Keep changes";
        Revert.Content = vietnamese ? "↺ Hoàn tác ngay" : "↺ Revert now";
        AutomationProperties.SetName(Keep, vietnamese ? "Giữ thiết lập" : "Keep changes");
        AutomationProperties.SetName(Revert, vietnamese ? "Hoàn tác ngay" : "Revert now");

        SourceInitialized += (_, _) => WindowPlacementHelper.ApplyDarkTitleBar(this);
        timer.Tick += (_, _) => UpdateCountdown();
        Loaded += (_, _) => { clock.Start(); UpdateCountdown(); timer.Start(); };
        Closed += (_, _) => timer.Stop();
    }

    private ObsidianConfirmDialog(string heading, string subtitle, string notice, string confirmLabel, string cancelLabel)
    {
        InitializeComponent();
        Title = $"PT ViewScale — {heading}";
        Heading.Text = heading;
        Subtitle.Text = subtitle;
        CountdownBody.Visibility = Visibility.Collapsed;
        NoticeRow.Margin = new Thickness(0, 14, 0, 18);
        Notice.Text = notice;
        Keep.Content = confirmLabel;
        Revert.Content = cancelLabel;
        Keep.IsDefault = false;
        Revert.IsDefault = true;
        AutomationProperties.SetName(Keep, confirmLabel);
        AutomationProperties.SetName(Revert, cancelLabel);
        SourceInitialized += (_, _) => WindowPlacementHelper.ApplyDarkTitleBar(this);
    }

    public static bool Confirm(Window owner, string summary, bool vietnamese = false, int timeoutSeconds = 15)
        => new ObsidianConfirmDialog(summary, vietnamese, timeoutSeconds) { Owner = owner }.ShowDialog() == true;

    public static bool ConfirmAction(Window owner, string heading, string subtitle, string notice, string confirmLabel, string cancelLabel)
        => new ObsidianConfirmDialog(heading, subtitle, notice, confirmLabel, cancelLabel) { Owner = owner }.ShowDialog() == true;

    private static (string resolution, string refresh, string mode) ParseSummary(string summary)
    {
        string target = summary.Split('→')[^1].Trim();
        var match = Regex.Match(target, @"^(\d+)\s*[×xX]\s*(\d+)\s*@\s*(\d+(?:[.,]\d+)?)\s*Hz(?:\s*[-–—|]\s*(.+))?$", RegexOptions.IgnoreCase);
        if (!match.Success || !int.TryParse(match.Groups[1].Value, out int width) ||
            !int.TryParse(match.Groups[2].Value, out int height) || width == 0 || height == 0)
            return (summary, "—", "—");
        int a = width, b = height;
        while (b != 0) (a, b) = (b, a % b);
        // ponytail: mode is unavailable in the current summary; supply it there before displaying it.
        return ($"{width} × {height} ({width / a}:{height / a})", $"{match.Groups[3].Value} Hz",
            match.Groups[4].Success ? match.Groups[4].Value.Trim() : "—");
    }

    [Conditional("DEBUG")]
    private static void CheckParsing()
    {
        Debug.Assert(ParseSummary("2560×1440 @ 144 Hz  →  1440×1080 @ 144 Hz") == ("1440 × 1080 (4:3)", "144 Hz", "—"));
        Debug.Assert(ParseSummary("unknown") == ("unknown", "—", "—"));
    }

    private void UpdateCountdown()
    {
        double remaining = Math.Max(0, totalSeconds - clock.Elapsed.TotalSeconds);
        Countdown.Text = Math.Ceiling(remaining).ToString();

        double fraction = Math.Min(remaining / totalSeconds, 0.9999);
        if (fraction > 0.001)
        {
            double angle = 2 * Math.PI * fraction;
            var figure = new PathFigure { StartPoint = new Point(60, 3.5) };
            figure.Segments.Add(new ArcSegment(
                new Point(60 + 56.5 * Math.Sin(angle), 60 - 56.5 * Math.Cos(angle)),
                new Size(56.5, 56.5),
                0,
                angle > Math.PI,
                SweepDirection.Clockwise,
                true));
            ProgressArc.Data = new PathGeometry(new[] { figure });
        }
        else
        {
            ProgressArc.Data = null;
        }

        if (remaining <= 0)
        {
            timer.Stop();
            DialogResult = false;
        }
    }

    private void Keep_Click(object sender, RoutedEventArgs e) => DialogResult = !hasCountdown || clock.Elapsed.TotalSeconds < totalSeconds;
    private void Revert_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
