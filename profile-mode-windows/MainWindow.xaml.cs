using System.ComponentModel;
using System.Windows;
using profile_mode_windows.ViewModels;
using profile_mode_windows.Services;
using profile_mode_windows.Models;
namespace profile_mode_windows;
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    public MainWindow(MainViewModel vm) { InitializeComponent(); DataContext = _vm = vm; SourceInitialized += (_, _) => { MicaService.Apply(this); _vm.Attach(this); }; }
    private void OpenSettings_Click(object sender, RoutedEventArgs e) { if (_vm.SelectedProfile is { } profile) _vm.BeginEdit(profile); else _vm.AddProfileCommand.Execute(null); }
    private void CloseSettings_Click(object sender, RoutedEventArgs e) => _vm.CancelEditing();
    private void Layout_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ApplicationDefinition app, Tag: string layout }) _vm.ApplyLayout(app, layout); }
    private void RemoveApplication_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ApplicationDefinition app }) _vm.RemoveApplication(app); }
    private void EditProfile_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ProfileDefinition profile }) _vm.BeginEdit(profile); }
    private void CaptureHotkey_Click(object sender, RoutedEventArgs e) => _vm.CaptureHotkey();
    private void ConfigureLayout_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ApplicationDefinition app }) { var picker = new LayoutPickerWindow(_vm.Screens, app.Screen) { Owner = this }; if (picker.ShowDialog() == true && picker.SelectedLayout is { } layout) { app.Screen = picker.SelectedScreen; _vm.ApplyLayout(app, layout); } } }
    protected override void OnClosing(CancelEventArgs e) { e.Cancel = true; Hide(); }
}
