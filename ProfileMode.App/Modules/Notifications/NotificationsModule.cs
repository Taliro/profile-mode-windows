using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.Notifications;

public static class NotificationsModule
{
    public static IServiceCollection AddNotificationsModule(this IServiceCollection services)
    {
        services.AddSingleton<ProfileActivationToast>();
        services.AddSingleton<IProfileActivationNotification>(provider =>
            provider.GetRequiredService<ProfileActivationToast>());
        return services;
    }
}
