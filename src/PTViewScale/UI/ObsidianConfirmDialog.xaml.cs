using System.Diagnostics;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace PTViewScale.UI;

public partial class ObsidianConfirmDialog : Window
{
    private readonly Stopwatch clock = new();
    private readonly DispatcherTimer timer = new() { Interval = TimeSpan.FromMilliseconds(100) };
    public ObsidianConfirmDialog(string summary, bool vietnamese = false)
    {
        InitializeComponent(); Summary.Text = summary;
        Heading.Text = vietnamese ? "Giữ thiết lập hiển thị?" : "Keep display settings?";
        Notice.Text = vietnamese ? "Tự động hoàn tác khi hết thời gian." : "Changes will automatically revert when time expires.";
        Keep.Content = vietnamese ? "Giữ thiết lập" : "Keep changes"; Revert.Content = vietnamese ? "Hoàn tác ngay" : "Revert now";
        timer.Tick += (_, _) => UpdateCountdown();
        Loaded += (_, _) => { clock.Start(); UpdateCountdown(); timer.Start(); };
        Closed += (_, _) => timer.Stop();
    }
    public static bool Confirm(Window owner, string summary, bool vietnamese = false) => new ObsidianConfirmDialog(summary, vietnamese) { Owner = owner }.ShowDialog() == true;
    private void UpdateCountdown()
    {
        double remaining = Math.Max(0, 15 - clock.Elapsed.TotalSeconds); Countdown.Text = Math.Ceiling(remaining).ToString();
        double angle = 2 * Math.PI * Math.Min(remaining / 15, 0.9999);
        var figure = new PathFigure { StartPoint = new Point(65, 3) };
        figure.Segments.Add(new ArcSegment(new Point(65 + 62 * Math.Sin(angle), 65 - 62 * Math.Cos(angle)), new Size(62, 62), 0, angle > Math.PI, SweepDirection.Clockwise, true));
        ProgressArc.Data = new PathGeometry(new[] { figure });
        if (remaining <= 0) { timer.Stop(); DialogResult = false; }
    }
    private void Keep_Click(object sender, RoutedEventArgs e) => DialogResult = true;
    private void Revert_Click(object sender, RoutedEventArgs e) => DialogResult = false;
}
