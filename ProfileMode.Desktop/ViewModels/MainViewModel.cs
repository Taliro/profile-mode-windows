namespace profile_mode_windows.ViewModels;

public sealed class MainViewModel(
    ProfileDashboardViewModel dashboard,
    ProfileEditorViewModel editor)
{
    public ProfileDashboardViewModel Dashboard { get; } = dashboard;
    public ProfileEditorViewModel Editor { get; } = editor;
}
