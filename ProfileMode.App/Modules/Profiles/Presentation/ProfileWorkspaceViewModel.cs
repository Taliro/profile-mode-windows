namespace ProfileMode.Modules.Profiles.Presentation;

public sealed class ProfileWorkspaceViewModel(
    ProfileDashboardViewModel dashboard,
    ProfileEditorViewModel editor)
{
    public ProfileDashboardViewModel Dashboard { get; } = dashboard;
    public ProfileEditorViewModel Editor { get; } = editor;
}


