using System.Windows;
using System.Windows.Controls;
using WpfButton = System.Windows.Controls.Button;

namespace ProfileMode.Modules.Profiles.Presentation;

public partial class ProfileEditor : System.Windows.Controls.UserControl
{
    public ProfileEditor() => InitializeComponent();

    private ProfileEditorViewModel? Editor => (DataContext as ProfileWorkspaceViewModel)?.Editor;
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


