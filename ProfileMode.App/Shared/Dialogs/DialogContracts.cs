namespace ProfileMode.Shared.Dialogs;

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
