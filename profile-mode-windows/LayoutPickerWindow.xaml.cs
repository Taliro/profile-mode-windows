using System.Collections.ObjectModel;
using System.Windows;
using profile_mode_windows.ViewModels;
namespace profile_mode_windows;
public partial class LayoutPickerWindow : Window
{
    public ObservableCollection<ScreenOption> Screens { get; }
    public int SelectedScreen { get; set; }
    public string? SelectedLayout { get; private set; }
    public LayoutPickerWindow(ObservableCollection<ScreenOption> screens, int selectedScreen) { Screens = screens; SelectedScreen = selectedScreen; InitializeComponent(); DataContext = this; SourceInitialized += (_, _) => Services.MicaService.Apply(this); }
    private void Layout_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { Tag: string layout }) { SelectedScreen = ScreenBox.SelectedValue is int screen ? screen : SelectedScreen; SelectedLayout = layout; DialogResult = true; Close(); } }
    private void Cancel_Click(object sender, RoutedEventArgs e) { DialogResult = false; Close(); }
}
