using System.Collections.ObjectModel;
using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles.Editing;

public interface IProfileCloneService
{
    ProfileDefinition Clone(ProfileDefinition profile);
}

public sealed class ProfileCloneService : IProfileCloneService
{
    public ProfileDefinition Clone(ProfileDefinition profile) => new()
    {
        Id = profile.Id, Name = profile.Name, Description = profile.Description,
        AccentColor = profile.AccentColor, Hotkey = profile.Hotkey,
        Applications = new ObservableCollection<ApplicationDefinition>(profile.Applications.Select(CloneApplication)),
        Shortcuts = new ObservableCollection<ShortcutDefinition>(profile.Shortcuts.Select(CloneAction))
    };

    private static ApplicationDefinition CloneApplication(ApplicationDefinition application) => new()
    {
        Path = application.Path, Arguments = application.Arguments, Screen = application.Screen,
        X = application.X, Y = application.Y, Width = application.Width,
        Height = application.Height, Layout = application.Layout
    };

    private static ShortcutDefinition CloneAction(ShortcutDefinition action) => new()
    {
        Type = action.Type, Name = action.Name, Path = action.Path, Command = action.Command,
        Keys = action.Keys, Arguments = action.Arguments, WorkingDirectory = action.WorkingDirectory,
        DelayMilliseconds = action.DelayMilliseconds
    };
}
