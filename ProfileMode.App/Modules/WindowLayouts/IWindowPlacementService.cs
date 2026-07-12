using System.Diagnostics;

namespace ProfileMode.Modules.WindowLayouts;

public interface IWindowPlacementService
{
    Task PlaceAsync(Process process, ApplicationDefinition application);
    void Focus(Process process);
}
