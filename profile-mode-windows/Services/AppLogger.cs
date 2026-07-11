using System.IO;
namespace profile_mode_windows.Services;

public interface IAppLogger
{
    void Info(string message);
    void Error(string message, Exception exception);
}

public sealed class FileAppLogger : IAppLogger
{
    private readonly object _sync = new();
    private readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ProfileMode", "app.log");

    public void Info(string message) => Write("INFO", message);
    public void Error(string message, Exception exception) => Write("ERROR", $"{message}{Environment.NewLine}{exception}");

    private void Write(string level, string message)
    {
        try
        {
            lock (_sync)
            {
                Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
                File.AppendAllText(_path, $"{DateTimeOffset.Now:yyyy-MM-dd HH:mm:ss.fff zzz} [{level}] {message}{Environment.NewLine}");
            }
        }
        catch { /* La journalisation ne doit jamais interrompre l'application. */ }
    }
}
