using System.Windows;

namespace profile_mode_windows.Infrastructure.Dialogs;

public sealed class FilePickerService : IFilePickerService
{
    public string? SelectApplication() => SelectFile(
        "Applications (*.exe)|*.exe|Tous les fichiers|*.*", "");

    public string? SelectScript(string currentPath) => SelectFile(
        "Scripts|*.ps1;*.bat;*.cmd|Tous les fichiers|*.*", currentPath);

    private static string? SelectFile(string filter, string currentPath)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = filter, FileName = currentPath };
        var owner = System.Windows.Application.Current?.MainWindow;
        var accepted = owner is null ? dialog.ShowDialog() : dialog.ShowDialog(owner);
        return accepted == true ? dialog.FileName : null;
    }
}
