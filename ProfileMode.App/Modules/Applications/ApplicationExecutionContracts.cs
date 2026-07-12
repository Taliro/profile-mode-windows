using System.Diagnostics;

namespace ProfileMode.Modules.Applications;

public interface IApplicationLauncher
{
    Task<Process?> LaunchAsync(ApplicationDefinition application);
}

public interface IProcessTerminator
{
    Task StopAsync(IEnumerable<Process> processes);
}
