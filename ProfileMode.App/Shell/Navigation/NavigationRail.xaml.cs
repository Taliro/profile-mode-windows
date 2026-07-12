using System.Windows;
using System.Windows.Controls;

namespace ProfileMode.App.Shell.Navigation;

public partial class NavigationRail : System.Windows.Controls.UserControl
{
    public NavigationRail() => InitializeComponent();

    private void CloseToTray(object sender, RoutedEventArgs e) => Window.GetWindow(this)?.Close();
}

