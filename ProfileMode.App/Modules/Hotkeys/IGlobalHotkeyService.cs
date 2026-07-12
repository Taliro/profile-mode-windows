namespace ProfileMode.Modules.Hotkeys;

public interface IGlobalHotkeyService
{
    void Attach(nint windowHandle, IEnumerable<ProfileDefinition> profiles, Action<ProfileDefinition> activated);
    void Refresh(IEnumerable<ProfileDefinition> profiles);
}
