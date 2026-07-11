using System.Diagnostics;
using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Abstractions;

public interface IAppLogger
{
    void Info(string message);
    void Error(string message, Exception exception);
}

public interface IApplicationLauncher
{
    Task<Process?> LaunchAsync(ApplicationDefinition application);
}

public interface IProcessTerminator
{
    Task StopAsync(IEnumerable<Process> processes);
}

public interface IWindowPlacementService
{
    Task PlaceAsync(Process process, ApplicationDefinition definition);
    void Focus(Process process);
}

public interface IKeyboardInputSender
{
    Task SendAsync(string shortcut);
}
