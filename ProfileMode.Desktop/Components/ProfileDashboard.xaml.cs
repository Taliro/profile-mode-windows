using System.Windows;
using System.Windows.Controls;
using profile_mode_windows.Models;
using profile_mode_windows.ViewModels;
using WpfButton = System.Windows.Controls.Button;

namespace profile_mode_windows.Components;

public partial class ProfileDashboard : System.Windows.Controls.UserControl
{
    public ProfileDashboard() => InitializeComponent();

    private void EditProfile(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { DataContext: ProfileDefinition profile } &&
            DataContext is MainViewModel viewModel)
            viewModel.Editor.BeginEdit(profile);
    }
}
