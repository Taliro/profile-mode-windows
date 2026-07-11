using System.Diagnostics;
using System.IO;
using profile_mode_windows.Models;

namespace profile_mode_windows.Services;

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

public sealed class ScriptExecutionStrategy(IAppLogger logger) : IActionExecutionStrategy
{
    public ActionType SupportedType => ActionType.Script;
    public ActionExecutionStage Stage => ActionExecutionStage.BeforeApplications;

    public async Task ExecuteAsync(ShortcutDefinition action)
    {
        if (action.DelayMilliseconds > 0) await Task.Delay(action.DelayMilliseconds);
        var startInfo = BuildStartInfo(action);
        if (startInfo is null) return;
        logger.Info($"Exécution de l'action : {action.Name}");
        Process.Start(startInfo);
    }

    private static ProcessStartInfo? BuildStartInfo(ShortcutDefinition action)
    {
        var path = Environment.ExpandEnvironmentVariables(action.Path);
        if (!File.Exists(path) && !Directory.Exists(path)) return null;
        var extension = Path.GetExtension(path);
        if (extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase))
            return new ProcessStartInfo("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{path}\" {action.Arguments}") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = ExpandWorkingDirectory(action, path) };
        if (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase))
            return new ProcessStartInfo("cmd.exe", $"/d /s /c \"\"{path}\" {action.Arguments}\"") { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = ExpandWorkingDirectory(action, path) };
        return new ProcessStartInfo(path, action.Arguments) { UseShellExecute = true, WorkingDirectory = ExpandWorkingDirectory(action, path) };
    }

    private static string ExpandWorkingDirectory(ShortcutDefinition action, string? path = null) =>
        string.IsNullOrWhiteSpace(action.WorkingDirectory)
            ? path is null ? Environment.CurrentDirectory : Path.GetDirectoryName(path) ?? Environment.CurrentDirectory
            : Environment.ExpandEnvironmentVariables(action.WorkingDirectory);
}

public sealed class CommandExecutionStrategy(IAppLogger logger) : IActionExecutionStrategy
{
    public ActionType SupportedType => ActionType.Commande;
    public ActionExecutionStage Stage => ActionExecutionStage.BeforeApplications;

    public async Task ExecuteAsync(ShortcutDefinition action)
    {
        if (string.IsNullOrWhiteSpace(action.Command))
            throw new InvalidOperationException("La commande à exécuter est obligatoire.");
        if (action.DelayMilliseconds > 0) await Task.Delay(action.DelayMilliseconds);

        var workingDirectory = string.IsNullOrWhiteSpace(action.WorkingDirectory)
            ? Environment.CurrentDirectory
            : Environment.ExpandEnvironmentVariables(action.WorkingDirectory);
        logger.Info($"Exécution de la commande : {action.Command}");
        Process.Start(new ProcessStartInfo("cmd.exe", $"/d /s /c \"{action.Command}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = workingDirectory
        });
    }
}
