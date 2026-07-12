using System.Windows;
using System.Windows.Controls;
using WpfButton = System.Windows.Controls.Button;

namespace ProfileMode.Modules.Profiles.Presentation;

public partial class ProfileDashboard : System.Windows.Controls.UserControl
{
    public ProfileDashboard() => InitializeComponent();

    private void EditProfile(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { DataContext: ProfileDefinition profile } &&
            DataContext is ProfileWorkspaceViewModel viewModel)
            viewModel.Editor.BeginEdit(profile);
    }
}


