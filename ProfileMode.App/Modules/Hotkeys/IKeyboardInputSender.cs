namespace ProfileMode.Modules.Hotkeys;

public interface IKeyboardInputSender
{
    Task SendAsync(string shortcut);
}
