using System.Collections.ObjectModel;

namespace profile_mode_windows.Models;
public sealed class ProfileDefinition
{
    public Guid Id { get; set; } = Guid.NewGuid();
    public string Name { get; set; } = "Nouveau profil";
    public string Description { get; set; } = "Mon espace de travail";
    public string AccentColor { get; set; } = "#6C63FF";
    public string Hotkey { get; set; } = "";
    public ObservableCollection<ApplicationDefinition> Applications { get; set; } = [];
    public ObservableCollection<ShortcutDefinition> Shortcuts { get; set; } = [];
    public override string ToString() => Name;
}
public sealed class ApplicationDefinition
{
    public string Path { get; set; } = "";
    public string DisplayName => System.IO.Path.GetFileName(Path);
    public string Arguments { get; set; } = "";
    public int Screen { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 1100;
    public int Height { get; set; } = 750;
    public string Layout { get; set; } = "Personnalisé";
}
public sealed class ShortcutDefinition
{
    public ActionType Type { get; set; } = ActionType.Raccourci;
    public string Name { get; set; } = "Action";
    public string Path { get; set; } = "";
    public string Command { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public int DelayMilliseconds { get; set; }
    public string Keys { get; set; } = "";
    public string ScriptDisplayName => System.IO.Path.GetFileName(Path);
}
public enum ActionType { Raccourci, Script, Commande }
public sealed class AppConfiguration { public List<ProfileDefinition> Profiles { get; set; } = []; public bool StartWithWindows { get; set; } public Guid? DefaultProfileId { get; set; } }
