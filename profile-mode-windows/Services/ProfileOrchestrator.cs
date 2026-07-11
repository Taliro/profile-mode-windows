using System.Diagnostics;
using profile_mode_windows.Models;

namespace profile_mode_windows.Services;

public interface IProfileOrchestrator
{
    Task ActivateAsync(ProfileDefinition profile);
    Task StopAsync();
}

public sealed class ProfileOrchestrator(
    IProcessService processService,
    IWindowPlacementService placement,
    IAppLogger logger)
    : IProfileOrchestrator
{
    private readonly List<Process> _running = [];
    private readonly SemaphoreSlim _gate = new(1, 1);

    public async Task ActivateAsync(ProfileDefinition profile)
    {
        await _gate.WaitAsync();
        try
        {
            logger.Info($"Activation du profil '{profile.Name}' ({profile.Id}).");
            await processService.StopAsync(_running);
            _running.Clear();
            foreach (var script in profile.Shortcuts.Where(action => action.Type == ActionType.Script))
                await processService.ExecuteShortcutAsync(script);
            foreach (var app in profile.Applications)
            {
                var process = await processService.StartAsync(app);
                if (process is null) continue;
                _running.Add(process);
                await placement.PlaceAsync(process, app);
            }

            if (_running.Count > 0) await Task.Delay(300);
            foreach (var shortcut in profile.Shortcuts.Where(action => action.Type == ActionType.Raccourci))
            {
                var target = _running.LastOrDefault(process =>
                {
                    try
                    {
                        return !process.HasExited && process.MainWindowHandle != IntPtr.Zero;
                    }
                    catch
                    {
                        return false;
                    }
                });
                if (target is not null)
                {
                    logger.Info($"Focus avant raccourci : {target.ProcessName} (PID {target.Id}).");
                    placement.Focus(target);
                    await Task.Delay(800);
                }
                else logger.Info("Aucune fenêtre cible disponible avant l'exécution du raccourci.");

                await processService.ExecuteShortcutAsync(shortcut);
            }

            logger.Info($"Profil '{profile.Name}' activé.");
        }
        catch (Exception exception)
        {
            logger.Error($"Échec de l'activation du profil '{profile.Name}'.", exception);
            throw;
        }
        finally
        {
            _gate.Release();
        }
    }

    public async Task StopAsync()
    {
        await _gate.WaitAsync();
        try
        {
            await processService.StopAsync(_running);
            _running.Clear();
        }
        finally
        {
            _gate.Release();
        }
    }
}