using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.App.Shell;

public static class ShellModule
{
    public static IServiceCollection AddShell(this IServiceCollection services) =>
        services.AddSingleton<TrayService>();
}
