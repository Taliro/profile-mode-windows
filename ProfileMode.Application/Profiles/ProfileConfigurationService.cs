using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles;

public interface IProfileConfigurationService
{
    Task<AppConfiguration> LoadAsync();
    Task SaveAsync(IEnumerable<ProfileDefinition> profiles, bool startWithWindows, Guid? defaultProfileId);
}

public sealed class ProfileConfigurationService(IProfileConfigurationRepository repository)
    : IProfileConfigurationService
{
    public Task<AppConfiguration> LoadAsync() => repository.LoadAsync();

    public Task SaveAsync(IEnumerable<ProfileDefinition> profiles, bool startWithWindows, Guid? defaultProfileId) =>
        repository.SaveAsync(new AppConfiguration
        {
            Profiles = profiles.ToList(),
            StartWithWindows = startWithWindows,
            DefaultProfileId = defaultProfileId
        });
}
