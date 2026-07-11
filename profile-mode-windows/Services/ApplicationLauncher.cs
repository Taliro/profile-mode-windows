using System.Diagnostics;
using System.IO;
using profile_mode_windows.Models;

namespace profile_mode_windows.Services;

public interface IApplicationLauncher
{
    Task<Process?> LaunchAsync(ApplicationDefinition application);
}

public sealed class ApplicationLauncher(IAppLogger logger) : IApplicationLauncher
{
    public async Task<Process?> LaunchAsync(ApplicationDefinition application)
    {
        var path = Environment.ExpandEnvironmentVariables(application.Path);
        if (!File.Exists(path))
        {
            logger.Info($"Application introuvable : {path}");
            return null;
        }

        logger.Info($"Lancement de l'application : {path} {application.Arguments}");
        var started = Process.Start(new ProcessStartInfo(path, application.Arguments) { UseShellExecute = true });
        var processName = Path.GetFileNameWithoutExtension(path);

        for (var attempt = 0; attempt < 80; attempt++)
        {
            var candidate = FindWindowProcess(processName, started);
            if (candidate is not null) return candidate;
            await Task.Delay(100);
        }

        return IsRunning(started) ? started : null;
    }

    private static Process? FindWindowProcess(string processName, Process? started)
    {
        if (HasWindow(started)) return started;
        return Process.GetProcessesByName(processName)
            .Where(HasWindow)
            .OrderByDescending(GetStartTime)
            .FirstOrDefault();
    }

    private static bool HasWindow(Process? process)
    {
        try
        {
            process?.Refresh();
            return process is { HasExited: false, MainWindowHandle: not 0 };
        }
        catch (InvalidOperationException) { return false; }
    }

    private static bool IsRunning(Process? process)
    {
        try { return process is { HasExited: false }; }
        catch (InvalidOperationException) { return false; }
    }

    private static DateTime GetStartTime(Process process)
    {
        try { return process.StartTime; }
        catch { return DateTime.MinValue; }
    }
}
