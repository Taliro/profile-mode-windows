namespace ProfileMode.Modules.WindowLayouts;

public interface IScreenCatalog
{
    IReadOnlyList<ScreenOption> GetScreens();
}
