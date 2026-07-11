using profile_mode_windows.ViewModels;

namespace profile_mode_windows.Bootstrap;

public sealed class ApplicationHost(MainWindow window, MainViewModel viewModel, TrayService tray)
{
    public void Start()
    {
        viewModel.ProfilesChanged += (_, _) => tray.Refresh();
        viewModel.ActiveProfileChanged += (_, _) => tray.Refresh();
        window.ReducedToTray += (_, _) => tray.ShowReducedNotification();
        System.Windows.Application.Current.MainWindow = window;
        window.Show();
    }
}
