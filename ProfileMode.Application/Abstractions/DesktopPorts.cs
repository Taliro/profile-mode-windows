using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Abstractions;

public sealed record LayoutSelection(int Screen, string Layout);

public interface IPopupDialogService
{
    string? CaptureHotkey();
    string? RequestCommand(string currentCommand);
    LayoutSelection? SelectLayout(IEnumerable<ScreenOption> screens, int selectedScreen);
}

public interface IFilePickerService
{
    string? SelectApplication();
    string? SelectScript(string currentPath);
}

public interface IScreenCatalog
{
    IReadOnlyList<ScreenOption> GetScreens();
}

public interface IStartupService
{
    bool IsEnabled();
    void SetEnabled(bool enabled);
}

public interface IGlobalHotkeyService
{
    void Attach(nint windowHandle, IEnumerable<ProfileDefinition> profiles, Action<ProfileDefinition> activated);
    void Refresh(IEnumerable<ProfileDefinition> profiles);
}
