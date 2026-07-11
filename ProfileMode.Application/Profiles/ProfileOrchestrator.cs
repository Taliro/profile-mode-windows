using System.Diagnostics;
using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles;

public interface IProfileOrchestrator
{
    Task ActivateAsync(ProfileDefinition profile);
    Task StopAsync();
}

public sealed class ProfileOrchestrator(
    IProfileApplicationCoordinator applications,
    IProfileActionCoordinator actions,
    IProcessTerminator terminator,
    IAppLogger logger) : IProfileOrchestrator
{
    private readonly List<Process> _running = [];
    private readonly SemaphoreSlim _gate = new(1, 1);

    public Task ActivateAsync(ProfileDefinition profile) => ExecuteExclusiveAsync(async () =>
    {
        logger.Info($"Activation du profil '{profile.Name}' ({profile.Id}).");
        await StopRunningProcessesAsync();
        await actions.ExecuteAsync(profile.Shortcuts, ActionExecutionStage.BeforeApplications, _running);
        _running.AddRange(await applications.LaunchAsync(profile.Applications));
        await actions.ExecuteAsync(profile.Shortcuts, ActionExecutionStage.AfterApplications, _running);
        logger.Info($"Profil '{profile.Name}' activé.");
    });

    public Task StopAsync() => ExecuteExclusiveAsync(StopRunningProcessesAsync);

    private async Task StopRunningProcessesAsync()
    {
        await terminator.StopAsync(_running);
        _running.Clear();
    }

    private async Task ExecuteExclusiveAsync(Func<Task> operation)
    {
        await _gate.WaitAsync();
        try { await operation(); }
        catch (Exception exception) { logger.Error("Échec de l'opération sur le profil.", exception); throw; }
        finally { _gate.Release(); }
    }
}
