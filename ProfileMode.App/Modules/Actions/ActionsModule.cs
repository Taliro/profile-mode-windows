using Microsoft.Extensions.DependencyInjection;

namespace ProfileMode.Modules.Actions;

public static class ActionsModule
{
    public static IServiceCollection AddActionsModule(this IServiceCollection services)
    {
        services.AddSingleton<IActionExecutionStrategy, KeyboardShortcutStrategy>();
        services.AddSingleton<IActionExecutionStrategy, ScriptExecutionStrategy>();
        services.AddSingleton<IActionExecutionStrategy, CommandExecutionStrategy>();
        services.AddSingleton<IActionExecutionDelegator, ActionExecutionDelegator>();
        services.AddSingleton<IActionDefinitionEditor, HotkeyActionEditor>();
        services.AddSingleton<IActionDefinitionEditor, ScriptFileActionEditor>();
        services.AddSingleton<IActionDefinitionEditor, CommandActionEditor>();
        services.AddSingleton<IActionDefinitionEditorDelegator, ActionDefinitionEditorDelegator>();
        return services;
    }
}
