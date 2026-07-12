using System.Windows;
using System.Windows.Controls;
using profile_mode_windows.Models;
using profile_mode_windows.ViewModels;
using WpfButton = System.Windows.Controls.Button;

namespace profile_mode_windows.Components;

public partial class ProfileEditor : System.Windows.Controls.UserControl
{
    public ProfileEditor() => InitializeComponent();

    private ProfileEditorViewModel? Editor => (DataContext as MainViewModel)?.Editor;
    private void CloseEditor(object sender, RoutedEventArgs e) => Editor?.CancelEditing();
    private void CaptureHotkey(object sender, RoutedEventArgs e) => Editor?.CaptureHotkey();

    private void RemoveApplication(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { DataContext: ApplicationDefinition application })
            Editor?.RemoveApplication(application);
    }

    private void ConfigureLayout(object sender, RoutedEventArgs e)
    {
        if (sender is WpfButton { DataContext: ApplicationDefinition application })
            Editor?.ConfigureLayout(application);
    }
}
