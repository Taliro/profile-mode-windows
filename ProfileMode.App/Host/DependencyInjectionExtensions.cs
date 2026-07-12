using Microsoft.Extensions.DependencyInjection;
using ProfileMode.App.Shell;
using ProfileMode.Modules.Actions;
using ProfileMode.Modules.Applications;
using ProfileMode.Modules.Hotkeys;
using ProfileMode.Modules.Notifications;
using ProfileMode.Modules.Profiles;
using ProfileMode.Modules.WindowLayouts;
using ProfileMode.Modules.WindowsStartup;
using ProfileMode.Shared;

namespace ProfileMode.App.Host;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddProfileMode(this IServiceCollection services,
        IApplicationLaunchContext launchContext)
    {
        services.AddSingleton(launchContext);
        services.AddSingleton<IApplicationLaunchContext>(launchContext);

        return services
            .AddSharedServices()
            .AddApplicationsModule()
            .AddHotkeysModule()
            .AddWindowLayoutsModule()
            .AddWindowsStartupModule()
            .AddNotificationsModule()
            .AddActionsModule()
            .AddProfilesModule()
            .AddShell()
            .AddSingleton<MainWindow>()
            .AddSingleton<ApplicationHost>();
    }
}
