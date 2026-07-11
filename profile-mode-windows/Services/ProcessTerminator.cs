using System.Diagnostics;

namespace profile_mode_windows.Services;

public interface IProcessTerminator
{
    Task StopAsync(IEnumerable<Process> processes);
}

public sealed class ProcessTerminator : IProcessTerminator
{
    public async Task StopAsync(IEnumerable<Process> processes)
    {
        foreach (var process in processes) await StopProcessAsync(process);
    }

    private static async Task StopProcessAsync(Process process)
    {
        try
        {
            if (process.HasExited) return;
            process.CloseMainWindow();
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(2));
            try { await process.WaitForExitAsync(timeout.Token); }
            catch (OperationCanceledException) { process.Kill(true); }
        }
        catch (InvalidOperationException) { }
    }
}
