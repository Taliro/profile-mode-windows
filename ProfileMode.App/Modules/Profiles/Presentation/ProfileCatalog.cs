using System.Collections.ObjectModel;

namespace ProfileMode.Modules.Profiles.Presentation;

public sealed class ProfileCatalog(IProfileConfigurationRepository repository)
{
    public ObservableCollection<ProfileDefinition> Profiles { get; } = [];
    public Guid? DefaultProfileId { get; set; }
    public bool StartWithWindows { get; set; }
    public event EventHandler? Changed;

    public async Task LoadAsync()
    {
        var stored = await repository.LoadAsync();
        Profiles.Clear();
        foreach (var profile in stored.Profiles) Profiles.Add(profile);
        DefaultProfileId = stored.DefaultProfileId;
        StartWithWindows = stored.StartWithWindows;
        NotifyChanged();
    }

    public async Task SaveAsync()
    {
        await repository.SaveAsync(new AppConfiguration
        {
            Profiles = Profiles.ToList(),
            StartWithWindows = StartWithWindows,
            DefaultProfileId = DefaultProfileId
        });
        NotifyChanged();
    }

    public void Add(ProfileDefinition profile) => Profiles.Add(profile);

    public void Replace(ProfileDefinition original, ProfileDefinition replacement)
    {
        var index = Profiles.IndexOf(original);
        if (index >= 0) Profiles[index] = replacement;
    }

    public void Remove(ProfileDefinition profile)
    {
        Profiles.Remove(profile);
        if (DefaultProfileId == profile.Id) DefaultProfileId = null;
    }

    public void NotifyChanged() => Changed?.Invoke(this, EventArgs.Empty);
}

