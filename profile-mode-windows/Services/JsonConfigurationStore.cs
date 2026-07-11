using System.IO;
using System.Text.Json;
using System.Collections.ObjectModel;
using profile_mode_windows.Models;
namespace profile_mode_windows.Services;
public interface IConfigurationStore { Task<AppConfiguration> LoadAsync(); Task SaveAsync(AppConfiguration configuration); }
public sealed class JsonConfigurationStore : IConfigurationStore
{
    private static readonly JsonSerializerOptions Options = new() { WriteIndented = true };
    private readonly string _path = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), "ProfileMode", "settings.json");
    private readonly string _legacyPath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "ProfileMode", "profiles.json");
    public async Task<AppConfiguration> LoadAsync()
    {
        if (!File.Exists(_path))
        {
            if (File.Exists(_legacyPath)) { Directory.CreateDirectory(Path.GetDirectoryName(_path)!); File.Copy(_legacyPath, _path); }
            else return new();
        }
        try
        {
            await using var stream = File.OpenRead(_path);
            var configuration = await JsonSerializer.DeserializeAsync<AppConfiguration>(stream, Options) ?? new();
            MigrateCommandActions(configuration);
            return configuration;
        }
        catch (JsonException)
        {
            try
            {
                var legacy = JsonSerializer.Deserialize<LegacyConfiguration>(await File.ReadAllTextAsync(_path), Options);
                return new() { Profiles = legacy?.Profiles.Select(p => new ProfileDefinition { Id = p.Id, Name = p.Name, Description = p.Description, AccentColor = p.AccentColor, Hotkey = p.Hotkey, Applications = new ObservableCollection<ApplicationDefinition>(p.Applications), Shortcuts = new ObservableCollection<ShortcutDefinition>(p.Shortcuts.Select(path => new ShortcutDefinition { Name = Path.GetFileNameWithoutExtension(path), Path = path })) }).ToList() ?? [] };
            }
            catch (JsonException) { return new(); }
        }
    }
    public async Task SaveAsync(AppConfiguration value) { Directory.CreateDirectory(Path.GetDirectoryName(_path)!); await using var stream = File.Create(_path); await JsonSerializer.SerializeAsync(stream, value, Options); }
    private static void MigrateCommandActions(AppConfiguration configuration)
    {
        foreach (var action in configuration.Profiles.SelectMany(profile => profile.Shortcuts))
            if (action.Type == ActionType.Script && !string.IsNullOrWhiteSpace(action.Command))
                action.Type = ActionType.Commande;
    }
    private sealed class LegacyConfiguration { public List<LegacyProfile> Profiles { get; set; } = []; }
    private sealed class LegacyProfile
    {
        public Guid Id { get; set; } = Guid.NewGuid(); public string Name { get; set; } = "Profil"; public string Description { get; set; } = ""; public string AccentColor { get; set; } = "#6C63FF"; public string Hotkey { get; set; } = "";
        public List<ApplicationDefinition> Applications { get; set; } = []; public List<string> Shortcuts { get; set; } = [];
    }
}
