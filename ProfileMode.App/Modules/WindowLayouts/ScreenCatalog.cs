using Forms = System.Windows.Forms;

namespace ProfileMode.Modules.WindowLayouts;

public sealed class ScreenCatalog : IScreenCatalog
{
    public IReadOnlyList<ScreenOption> GetScreens() => Screen.AllScreens.Select((screen, index) =>
    {
        var area = screen.WorkingArea;
        var suffix = screen.Primary ? " · Principal" : "";
        return new ScreenOption(index, $"Écran {index + 1} · {area.Width} × {area.Height}{suffix}", area.Width, area.Height);
    }).ToList();
}

