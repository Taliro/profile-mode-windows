using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Shared;

public static class SharedServicesModule
{
    public static IServiceCollection AddSharedServices(this IServiceCollection services)
    {
        services.AddSingleton<IAppLogger, FileAppLogger>();
        services.AddSingleton<IFilePickerService, FilePickerService>();
        services.AddSingleton<PopupDialogService>();
        services.AddSingleton<IPopupDialogService>(provider => provider.GetRequiredService<PopupDialogService>());
        return services;
    }
}
