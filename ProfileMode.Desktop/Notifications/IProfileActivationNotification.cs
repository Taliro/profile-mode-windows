namespace profile_mode_windows.Desktop.Notifications;

public interface IProfileActivationNotification
{
    void Show(string profileName, string accentColor);
}
