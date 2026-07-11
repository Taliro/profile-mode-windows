using profile_mode_windows.Models;

namespace profile_mode_windows.Services;

public sealed record LayoutSelection(int Screen, string Layout);

public interface IPopupDialogService
{
    string? CaptureHotkey();
    string? RequestCommand(string currentCommand);
    LayoutSelection? SelectLayout(IEnumerable<ScreenOption> screens, int selectedScreen);
}

public sealed class PopupDialogService : IPopupDialogService
{
    private PopupDialogHost? _host;

    public void Attach(PopupDialogHost host) => _host = host;
    public string? CaptureHotkey() => Host.CaptureHotkey();
    public string? RequestCommand(string currentCommand) => Host.RequestCommand(currentCommand);
    public LayoutSelection? SelectLayout(IEnumerable<ScreenOption> screens, int selectedScreen) => Host.SelectLayout(screens, selectedScreen);

    private PopupDialogHost Host => _host ?? throw new InvalidOperationException("L'hôte de popup n'est pas attaché.");
}
