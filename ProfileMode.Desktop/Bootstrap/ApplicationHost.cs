using profile_mode_windows.ViewModels;

namespace profile_mode_windows.Bootstrap;

public sealed class ApplicationHost(MainWindow window, ProfileCatalog catalog,
    ProfileDashboardViewModel dashboard, TrayService tray)
{
    public async Task StartAsync()
    {
        catalog.Changed += (_, _) => tray.Refresh();
        dashboard.ActiveProfileChanged += (_, _) => tray.Refresh();
        window.ReducedToTray += (_, _) => tray.ShowReducedNotification();
        System.Windows.Application.Current.MainWindow = window;
        window.Show();
        await dashboard.InitializeAsync();
    }
}
