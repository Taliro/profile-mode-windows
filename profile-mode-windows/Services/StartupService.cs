using Microsoft.Win32;
namespace profile_mode_windows.Services;
public interface IStartupService { bool IsEnabled(); void SetEnabled(bool enabled); }
public sealed class StartupService : IStartupService
{
    private const string RunKey = @"Software\Microsoft\Windows\CurrentVersion\Run";
    private const string AppName = "ProfileMode";
    public bool IsEnabled() { using var key = Registry.CurrentUser.OpenSubKey(RunKey); return key?.GetValue(AppName) is string; }
    public void SetEnabled(bool enabled) { using var key = Registry.CurrentUser.CreateSubKey(RunKey); if (enabled) key.SetValue(AppName, $"\"{Environment.ProcessPath}\" --startup"); else key.DeleteValue(AppName, false); }
}
