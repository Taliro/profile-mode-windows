using System.Windows;
using System.Windows.Controls;

namespace profile_mode_windows.Components;

public partial class NavigationRail : System.Windows.Controls.UserControl
{
    public NavigationRail() => InitializeComponent();

    private void CloseToTray(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
}
