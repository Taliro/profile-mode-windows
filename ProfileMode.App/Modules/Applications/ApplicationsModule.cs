using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.Applications;

public static class ApplicationsModule
{
    public static IServiceCollection AddApplicationsModule(this IServiceCollection services) => services
        .AddSingleton<IApplicationLauncher, ApplicationLauncher>()
        .AddSingleton<IProcessTerminator, ProcessTerminator>();
}
