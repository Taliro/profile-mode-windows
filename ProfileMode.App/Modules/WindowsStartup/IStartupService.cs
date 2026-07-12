namespace ProfileMode.Modules.WindowsStartup;

public interface IStartupService
{
    bool IsEnabled();
    void SetEnabled(bool enabled);
}
