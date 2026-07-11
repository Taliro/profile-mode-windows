namespace profile_mode_windows.Bootstrap;

public interface IApplicationLaunchContext
{
    bool ActivateDefaultProfile { get; }
}

public sealed record ApplicationLaunchContext(bool ActivateDefaultProfile) : IApplicationLaunchContext;
