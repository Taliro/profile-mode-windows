using System.Collections.ObjectModel;

namespace ProfileMode.Modules.Profiles;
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

