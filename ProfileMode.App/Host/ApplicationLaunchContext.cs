namespace ProfileMode.App.Host;

public interface IApplicationLaunchContext
{
    bool ActivateDefaultProfile { get; }
}

public sealed record ApplicationLaunchContext(bool ActivateDefaultProfile) : IApplicationLaunchContext;

