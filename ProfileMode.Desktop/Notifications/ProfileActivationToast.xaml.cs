using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace profile_mode_windows.Desktop.Notifications;

public partial class ProfileActivationToast : Window, IProfileActivationNotification
{
    private readonly DispatcherTimer _dismissTimer = new() { Interval = TimeSpan.FromSeconds(3) };

    public ProfileActivationToast()
    {
        InitializeComponent();
        _dismissTimer.Tick += Dismiss;
    }

    public void Show(string profileName, string accentColor)
    {
        ProfileNameText.Text = profileName;
        AccentIndicator.Fill = ParseAccentColor(accentColor);
        Left = SystemParameters.WorkArea.Left + 24;
        Top = SystemParameters.WorkArea.Top + 24;
        _dismissTimer.Stop();
        _dismissTimer.Start();
        if (!IsVisible) base.Show();
    }

    private void Dismiss(object? sender, EventArgs e)
    {
        _dismissTimer.Stop();
        Hide();
    }

    private static System.Windows.Media.Brush ParseAccentColor(string color)
    {
        try { return (System.Windows.Media.Brush)new BrushConverter().ConvertFromString(color)!; }
        catch (FormatException) { return System.Windows.Media.Brushes.MediumPurple; }
        catch (NotSupportedException) { return System.Windows.Media.Brushes.MediumPurple; }
    }
}
