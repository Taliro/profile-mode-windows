namespace ProfileMode.Modules.Profiles.Storage;

public interface IProfileConfigurationRepository
{
    Task<AppConfiguration> LoadAsync();
    Task SaveAsync(AppConfiguration configuration);
}
