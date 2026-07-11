namespace profile_mode_windows.Models;

public sealed class AppConfiguration
{
    public List<ProfileDefinition> Profiles { get; set; } = [];
    public bool StartWithWindows { get; set; }
    public Guid? DefaultProfileId { get; set; }
}
