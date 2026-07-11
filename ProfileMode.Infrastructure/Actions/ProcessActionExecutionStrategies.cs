using System.Diagnostics;
using System.IO;
using profile_mode_windows.Application.Actions;
using profile_mode_windows.Models;

namespace profile_mode_windows.Infrastructure.Actions;

public sealed class ScriptExecutionStrategy(IAppLogger logger) : IActionExecutionStrategy
{
    public ActionType SupportedType => ActionType.Script;
    public ActionExecutionStage Stage => ActionExecutionStage.BeforeApplications;

    public async Task ExecuteAsync(ShortcutDefinition action)
    {
        if (action.DelayMilliseconds > 0) await Task.Delay(action.DelayMilliseconds);
        var startInfo = BuildStartInfo(action);
        if (startInfo is null) return;
        logger.Info($"Exécution du script : {action.Path}");
        Process.Start(startInfo);
    }

    private static ProcessStartInfo? BuildStartInfo(ShortcutDefinition action)
    {
        var path = Environment.ExpandEnvironmentVariables(action.Path);
        if (!File.Exists(path) && !Directory.Exists(path)) return null;
        var extension = Path.GetExtension(path);
        if (extension.Equals(".ps1", StringComparison.OrdinalIgnoreCase))
            return Hidden("powershell.exe", $"-NoProfile -ExecutionPolicy Bypass -File \"{path}\" {action.Arguments}", action, path);
        if (extension.Equals(".cmd", StringComparison.OrdinalIgnoreCase) || extension.Equals(".bat", StringComparison.OrdinalIgnoreCase))
            return Hidden("cmd.exe", $"/d /s /c \"\"{path}\" {action.Arguments}\"", action, path);
        return new ProcessStartInfo(path, action.Arguments) { UseShellExecute = true, WorkingDirectory = WorkingDirectory(action, path) };
    }

    private static ProcessStartInfo Hidden(string executable, string arguments, ShortcutDefinition action, string path) =>
        new(executable, arguments) { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = WorkingDirectory(action, path) };

    private static string WorkingDirectory(ShortcutDefinition action, string path) =>
        string.IsNullOrWhiteSpace(action.WorkingDirectory)
            ? Path.GetDirectoryName(path) ?? Environment.CurrentDirectory
            : Environment.ExpandEnvironmentVariables(action.WorkingDirectory);
}

public sealed class CommandExecutionStrategy(IAppLogger logger) : IActionExecutionStrategy
{
    public ActionType SupportedType => ActionType.Commande;
    public ActionExecutionStage Stage => ActionExecutionStage.BeforeApplications;

    public async Task ExecuteAsync(ShortcutDefinition action)
    {
        if (string.IsNullOrWhiteSpace(action.Command)) throw new InvalidOperationException("La commande à exécuter est obligatoire.");
        if (action.DelayMilliseconds > 0) await Task.Delay(action.DelayMilliseconds);
        logger.Info($"Exécution de la commande : {action.Command}");
        Process.Start(new ProcessStartInfo("cmd.exe", $"/d /s /c \"{action.Command}\"")
        {
            UseShellExecute = false,
            CreateNoWindow = true,
            WorkingDirectory = string.IsNullOrWhiteSpace(action.WorkingDirectory)
                ? Environment.CurrentDirectory
                : Environment.ExpandEnvironmentVariables(action.WorkingDirectory)
        });
    }
}
