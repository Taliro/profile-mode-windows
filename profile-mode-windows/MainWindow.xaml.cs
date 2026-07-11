using System.ComponentModel;
using System.Windows;
using profile_mode_windows.ViewModels;
using profile_mode_windows.Services;
using profile_mode_windows.Models;
namespace profile_mode_windows;
public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private readonly IPopupDialogService _popupDialogs;
    private bool _allowClose;
    public event EventHandler? ReducedToTray;
    public MainWindow(MainViewModel vm, PopupDialogService popupDialogs) { InitializeComponent(); DataContext = _vm = vm; _popupDialogs = popupDialogs; popupDialogs.Attach(PopupHost); SourceInitialized += (_, _) => { MicaService.Apply(this); _vm.Attach(this); }; }
    private void OpenSettings_Click(object sender, RoutedEventArgs e) { if (_vm.SelectedProfile is { } profile) _vm.BeginEdit(profile); else _vm.AddProfileCommand.Execute(null); }
    private void CloseSettings_Click(object sender, RoutedEventArgs e) => _vm.CancelEditing();
    private void RemoveApplication_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ApplicationDefinition app }) _vm.RemoveApplication(app); }
    private void EditProfile_Click(object sender, RoutedEventArgs e) { if (sender is System.Windows.Controls.Button { DataContext: ProfileDefinition profile }) _vm.BeginEdit(profile); }
    private void CaptureHotkey_Click(object sender, RoutedEventArgs e) => _vm.CaptureHotkey();
    private void ConfigureLayout_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not System.Windows.Controls.Button { DataContext: ApplicationDefinition app }) return;
        var selection = _popupDialogs.SelectLayout(_vm.Screens, app.Screen);
        if (selection is null) return;
        app.Screen = selection.Screen;
        _vm.ApplyLayout(app, selection.Layout);
    }
    private void CloseToTray_Click(object sender, RoutedEventArgs e) => Close();
    private void DragWindow(object sender, System.Windows.Input.MouseButtonEventArgs e)
    {
        if (e.LeftButton == System.Windows.Input.MouseButtonState.Pressed) DragMove();
    }
    public void RequestShutdown()
    {
        _allowClose = true;
        Close();
        System.Windows.Application.Current.Shutdown();
    }
    protected override void OnClosing(CancelEventArgs e)
    {
        if (_allowClose) return;
        e.Cancel = true;
        Hide();
        ReducedToTray?.Invoke(this, EventArgs.Empty);
    }
}
