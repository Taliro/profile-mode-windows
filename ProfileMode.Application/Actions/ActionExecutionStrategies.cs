using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Actions;

public enum ActionExecutionStage { BeforeApplications, AfterApplications }

public interface IActionExecutionStrategy
{
    ActionType SupportedType { get; }
    ActionExecutionStage Stage { get; }
    Task ExecuteAsync(ShortcutDefinition action);
}

public interface IActionExecutionDelegator
{
    ActionExecutionStage GetStage(ShortcutDefinition action);
    Task ExecuteAsync(ShortcutDefinition action);
}

public sealed class ActionExecutionDelegator(IEnumerable<IActionExecutionStrategy> strategies) : IActionExecutionDelegator
{
    private readonly IReadOnlyDictionary<ActionType, IActionExecutionStrategy> _strategies =
        strategies.ToDictionary(strategy => strategy.SupportedType);

    public ActionExecutionStage GetStage(ShortcutDefinition action) => Resolve(action).Stage;
    public Task ExecuteAsync(ShortcutDefinition action) => Resolve(action).ExecuteAsync(action);

    private IActionExecutionStrategy Resolve(ShortcutDefinition action) =>
        _strategies.TryGetValue(action.Type, out var strategy)
            ? strategy
            : throw new NotSupportedException($"Le type d'action '{action.Type}' n'est pas supporté.");
}

public sealed class KeyboardShortcutStrategy(IKeyboardInputSender sender, IAppLogger logger) : IActionExecutionStrategy
{
    public ActionType SupportedType => ActionType.Raccourci;
    public ActionExecutionStage Stage => ActionExecutionStage.AfterApplications;

    public async Task ExecuteAsync(ShortcutDefinition action)
    {
        await DelayAsync(action);
        logger.Info($"Exécution du raccourci clavier : {action.Keys}");
        await sender.SendAsync(action.Keys);
    }

    private static Task DelayAsync(ShortcutDefinition action) =>
        action.DelayMilliseconds > 0 ? Task.Delay(action.DelayMilliseconds) : Task.CompletedTask;
}
