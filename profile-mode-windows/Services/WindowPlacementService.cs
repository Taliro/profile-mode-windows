using System.Diagnostics;
using System.Runtime.InteropServices;
using profile_mode_windows.Models;
using Forms = System.Windows.Forms;
namespace profile_mode_windows.Services;
public interface IWindowPlacementService { Task PlaceAsync(Process process, ApplicationDefinition definition); void Focus(Process process); }
public sealed class WindowPlacementService(IAppLogger logger) : IWindowPlacementService
{
    [DllImport("user32.dll", SetLastError = true)] private static extern bool SetWindowPos(IntPtr hWnd, IntPtr after, int x, int y, int cx, int cy, uint flags);
    [DllImport("user32.dll")] private static extern bool SetForegroundWindow(IntPtr hWnd);
    [DllImport("user32.dll")] private static extern IntPtr GetForegroundWindow();
    public async Task PlaceAsync(Process process, ApplicationDefinition app)
    {
        for (var i = 0; i < 50 && !process.HasExited; i++) { process.Refresh(); if (process.MainWindowHandle != IntPtr.Zero) { var screens = Forms.Screen.AllScreens; var area = screens[Math.Clamp(app.Screen, 0, screens.Length - 1)].WorkingArea; SetWindowPos(process.MainWindowHandle, IntPtr.Zero, area.X + app.X, area.Y + app.Y, Math.Min(app.Width, area.Width), Math.Min(app.Height, area.Height), 0x0040); SetForegroundWindow(process.MainWindowHandle); logger.Info($"Fenêtre placée : {process.ProcessName}, écran {app.Screen}, zone {app.X},{app.Y} {app.Width}x{app.Height}."); return; } await Task.Delay(100); }
    }
    public void Focus(Process process) { try { process.Refresh(); if (!process.HasExited && process.MainWindowHandle != IntPtr.Zero) { var focused = SetForegroundWindow(process.MainWindowHandle); logger.Info($"SetForegroundWindow PID {process.Id} : {focused}; cible=0x{process.MainWindowHandle:X}, premier-plan=0x{GetForegroundWindow():X}."); } } catch (InvalidOperationException exception) { logger.Error("Impossible de donner le focus à l'application.", exception); } }
}
