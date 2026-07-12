using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.WindowsStartup;

public static class WindowsStartupModule
{
    public static IServiceCollection AddWindowsStartupModule(this IServiceCollection services) =>
        services.AddSingleton<IStartupService, StartupService>();
}
