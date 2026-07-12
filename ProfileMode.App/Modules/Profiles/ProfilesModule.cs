using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.Profiles;

public static class ProfilesModule
{
    public static IServiceCollection AddProfilesModule(this IServiceCollection services) => services
        .AddSingleton<IProfileConfigurationRepository, JsonProfileConfigurationRepository>()
        .AddSingleton<IProfileApplicationCoordinator, ProfileApplicationCoordinator>()
        .AddSingleton<IProfileActionCoordinator, ProfileActionCoordinator>()
        .AddSingleton<IProfileOrchestrator, ProfileOrchestrator>()
        .AddSingleton<IProfileCloneService, ProfileCloneService>()
        .AddSingleton<ProfileCatalog>()
        .AddSingleton<ProfileDashboardViewModel>()
        .AddSingleton<ProfileEditorViewModel>()
        .AddSingleton<ProfileWorkspaceViewModel>();
}

