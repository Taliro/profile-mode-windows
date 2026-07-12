using Microsoft.Extensions.DependencyInjection;
using profile_mode_windows.ViewModels;

namespace profile_mode_windows.Bootstrap;

public static class DependencyInjectionExtensions
{
    public static IServiceCollection AddProfileMode(this IServiceCollection services, IApplicationLaunchContext launchContext)
    {
        services.AddSingleton(launchContext);
        services.AddSingleton<IApplicationLaunchContext>(launchContext);

        services.AddSingleton<IAppLogger, FileAppLogger>();
        services.AddSingleton<IProfileConfigurationRepository, JsonProfileConfigurationRepository>();
        services.AddSingleton<IProfileConfigurationService, ProfileConfigurationService>();
        services.AddSingleton<IGlobalHotkeyService, GlobalHotkeyService>();
        services.AddSingleton<IStartupService, StartupService>();
        services.AddSingleton<IFilePickerService, FilePickerService>();

        services.AddSingleton<IApplicationLauncher, ApplicationLauncher>();
        services.AddSingleton<IProcessTerminator, ProcessTerminator>();
        services.AddSingleton<IWindowPlacementService, WindowPlacementService>();
        services.AddSingleton<IKeyboardInputSender, KeyboardInputSender>();

        services.AddSingleton<IActionExecutionStrategy, KeyboardShortcutStrategy>();
        services.AddSingleton<IActionExecutionStrategy, ScriptExecutionStrategy>();
        services.AddSingleton<IActionExecutionStrategy, CommandExecutionStrategy>();
        services.AddSingleton<IActionExecutionDelegator, ActionExecutionDelegator>();

        services.AddSingleton<IProfileApplicationCoordinator, ProfileApplicationCoordinator>();
        services.AddSingleton<IProfileActionCoordinator, ProfileActionCoordinator>();
        services.AddSingleton<IProfileOrchestrator, ProfileOrchestrator>();

        services.AddSingleton<PopupDialogService>();
        services.AddSingleton<IPopupDialogService>(provider => provider.GetRequiredService<PopupDialogService>());
        services.AddSingleton<IActionDefinitionEditor, HotkeyActionEditor>();
        services.AddSingleton<IActionDefinitionEditor, ScriptFileActionEditor>();
        services.AddSingleton<IActionDefinitionEditor, CommandActionEditor>();
        services.AddSingleton<IActionDefinitionEditorDelegator, ActionDefinitionEditorDelegator>();

        services.AddSingleton<IProfileCloneService, ProfileCloneService>();
        services.AddSingleton<IScreenCatalog, ScreenCatalog>();
        services.AddSingleton<IWindowLayoutService, WindowLayoutService>();
        services.AddSingleton<ProfileActivationToast>();
        services.AddSingleton<IProfileActivationNotification>(provider =>
            provider.GetRequiredService<ProfileActivationToast>());

        services.AddSingleton<ProfileCatalog>();
        services.AddSingleton<ProfileDashboardViewModel>();
        services.AddSingleton<ProfileEditorViewModel>();
        services.AddSingleton<MainViewModel>();
        services.AddSingleton<MainWindow>();
        services.AddSingleton<TrayService>();
        services.AddSingleton<ApplicationHost>();
        return services;
    }
}
