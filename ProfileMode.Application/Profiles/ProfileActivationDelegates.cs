using System.Diagnostics;
using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles;

public interface IProfileApplicationCoordinator
{
    Task<IReadOnlyList<Process>> LaunchAsync(IEnumerable<ApplicationDefinition> applications);
}

public sealed class ProfileApplicationCoordinator(IApplicationLauncher launcher, IWindowPlacementService placement)
    : IProfileApplicationCoordinator
{
    public async Task<IReadOnlyList<Process>> LaunchAsync(IEnumerable<ApplicationDefinition> applications)
    {
        var running = new List<Process>();
        foreach (var application in applications)
        {
            var process = await launcher.LaunchAsync(application);
            if (process is null) continue;
            running.Add(process);
            await placement.PlaceAsync(process, application);
        }  
        return running;
    }
}

public interface IProfileActionCoordinator
{
    Task ExecuteAsync(IEnumerable<ShortcutDefinition> actions, ActionExecutionStage stage, IReadOnlyList<Process> running);
}

public sealed class ProfileActionCoordinator(IActionExecutionDelegator delegator, IWindowPlacementService placement, IAppLogger logger)
    : IProfileActionCoordinator
{
    public async Task ExecuteAsync(IEnumerable<ShortcutDefinition> actions, ActionExecutionStage stage, IReadOnlyList<Process> running)
    {
        foreach (var action in actions.Where(action => delegator.GetStage(action) == stage))
        {
            if (stage == ActionExecutionStage.AfterApplications) await FocusLastWindowAsync(running);
            await delegator.ExecuteAsync(action);
        }
    }

    private async Task FocusLastWindowAsync(IReadOnlyList<Process> running)
    {
        var target = running.LastOrDefault(HasWindow);
        if (target is null) { logger.Info("Aucune fenêtre cible disponible avant le raccourci."); return; }
        placement.Focus(target);
        await Task.Delay(800);
    }

    private static bool HasWindow(Process process)
    {
        try { return !process.HasExited && process.MainWindowHandle != IntPtr.Zero; }
        catch { return false; }
    }
}
