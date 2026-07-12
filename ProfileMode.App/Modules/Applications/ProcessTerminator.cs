using System.Diagnostics;

namespace ProfileMode.Modules.Applications;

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

