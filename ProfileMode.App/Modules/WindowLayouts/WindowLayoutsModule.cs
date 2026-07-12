using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.WindowLayouts;

public static class WindowLayoutsModule
{
    public static IServiceCollection AddWindowLayoutsModule(this IServiceCollection services) => services
        .AddSingleton<IWindowPlacementService, WindowPlacementService>()
        .AddSingleton<IScreenCatalog, ScreenCatalog>()
        .AddSingleton<IWindowLayoutService, WindowLayoutService>();
}
