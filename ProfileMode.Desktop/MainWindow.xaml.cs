using System.ComponentModel;
using System.Windows;
using profile_mode_windows.ViewModels;

namespace profile_mode_windows;

public partial class MainWindow : Window
{
    private readonly MainViewModel _vm;
    private bool _allowClose;
    public event EventHandler? ReducedToTray;

    public MainWindow(MainViewModel vm, PopupDialogService popupDialogs)
    {
        InitializeComponent();
        DataContext = _vm = vm;
        popupDialogs.Attach(PopupHost);
        SourceInitialized += (_, _) =>
        {
            MicaService.Apply(this);
            _vm.Dashboard.Attach(this);
        };
    }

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
