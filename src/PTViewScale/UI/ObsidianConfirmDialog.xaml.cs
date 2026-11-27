using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PTViewScale.UI;

public partial class ObsidianConfirmDialog : Window
{
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    private readonly int totalSeconds;

    public ObsidianConfirmDialog(string summary, bool vietnamese = false, int timeoutSeconds = 15)
    {
        totalSeconds = Math.Max(3, timeoutSeconds);
        InitializeComponent();
        Summary.Text = summary;
        BadgeText.Text = vietnamese ? $"HOÀN TÁC AN TOÀN · {totalSeconds}S" : $"SAFETY ROLLBACK · {totalSeconds}S";
        Heading.Text = vietnamese ? "Giữ thiết lập hiển thị mới?" : "Keep new display settings?";
        UnitText.Text = vietnamese ? "giây" : "sec";
        Notice.Text = vietnamese
            ? "Nếu màn hình bị đen hoặc không rõ, không cần bấm gì — chế độ hiển thị sẽ tự khôi phục khi hết giờ."
            : "If your screen looks wrong or blank, do nothing — your previous display mode will automatically restore.";
        Keep.Content = vietnamese ? "Giữ thiết lập" : "Keep changes";
        Revert.Content = vietnamese ? "Hoàn tác ngay" : "Revert now";

        SourceInitialized += (_, _) => WindowPlacementHelper.ApplyDarkTitleBar(this);
        timer.Tick += (_, _) => UpdateCountdown();
        Loaded += (_, _) => { clock.Start(); UpdateCountdown(); timer.Start(); };
        Closed += (_, _) => timer.Stop();
    }

    public static bool Confirm(Window owner, string summary, bool vietnamese = false, int timeoutSeconds = 15)
        => new ObsidianConfirmDialog(summary, vietnamese, timeoutSeconds) { Owner = owner }.ShowDialog() == true;

    private void UpdateCountdown()
    {
        double remaining = Math.Max(0, totalSeconds - clock.Elapsed.TotalSeconds);
        Countdown.Text = Math.Ceiling(remaining).ToString();

        double fraction = Math.Min(remaining / totalSeconds, 0.9999);
        if (fraction > 0.001)
        {
            double angle = 2 * Math.PI * fraction;
            var figure = new PathFigure { StartPoint = new Point(66, 3) };
            figure.Segments.Add(new ArcSegment(
                new Point(66 + 63 * Math.Sin(angle), 66 - 63 * Math.Cos(angle)),
                new Size(63, 63),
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

    private void Keep_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    private void Revert_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
