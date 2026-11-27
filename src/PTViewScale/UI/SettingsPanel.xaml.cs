using System.Windows;
using System.Windows.Controls;

namespace PTViewScale.UI;

public partial class SettingsPanel : UserControl
{
    public event EventHandler? SettingsChanged;
    public event EventHandler<string>? ActionRequested;
    public SettingsPanel() => InitializeComponent();
    public int LanguageIndex { get => LanguageChoice.SelectedIndex; set => LanguageChoice.SelectedIndex = value; }
    public bool MinimizeToTray { get => Tray.IsChecked == true; set => Tray.IsChecked = value; }
    public bool StartWithWindows { get => Startup.IsChecked == true; set => Startup.IsChecked = value; }
    public bool AnimationsEnabled { get => Animations.IsChecked == true; set => Animations.IsChecked = value; }
    public string ToggleHotkey { get => ToggleShortcut.Text; set => ToggleShortcut.Text = value; }
    public string RestoreHotkey { get => RestoreShortcut.Text; set => RestoreShortcut.Text = value; }
    public string Version { set { CurrentVersion.Text = value; AboutVersion.Text = value; } }
    public string Status { set => UpdateStatus.Text = value; }
    private void Changed(object sender, RoutedEventArgs e) { if (IsLoaded) SettingsChanged?.Invoke(this, EventArgs.Empty); }
    private void Action_Click(object sender, RoutedEventArgs e) => ActionRequested?.Invoke(this, (string)((Button)sender).Tag);
    private void Navigation_SelectionChanged(object sender, SelectionChangedEventArgs e)
    {
        if (GeneralPanel is null) return;
        var panels = new[] { GeneralPanel, KeyboardPanel, UpdatesPanel, DiagnosticsPanel, AboutPanel };
        for (int i = 0; i < panels.Length; i++) panels[i].Visibility = i == Navigation.SelectedIndex ? Visibility.Visible : Visibility.Collapsed;
    }
}

