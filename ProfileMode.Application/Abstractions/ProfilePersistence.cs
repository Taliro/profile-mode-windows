using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Abstractions;

public interface IProfileConfigurationRepository
{
    Task<AppConfiguration> LoadAsync();
    Task SaveAsync(AppConfiguration configuration);
}
