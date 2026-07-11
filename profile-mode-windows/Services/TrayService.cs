using System.Drawing;
using System.Windows;
using profile_mode_windows.ViewModels;
using Forms = System.Windows.Forms;
namespace profile_mode_windows.Services;
public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon = new() { Icon = LoadIcon(), Text = "Profile Mode", Visible = true };
    private readonly Window _window; private readonly MainViewModel _vm;
    public TrayService(Window window, MainViewModel vm) { _window = window; _vm = vm; _icon.DoubleClick += (_, _) => Show(); Refresh(); }
    public void Refresh()
    {
        var menu = new Forms.ContextMenuStrip();
        foreach (var profile in _vm.Profiles) { var item = menu.Items.Add($"Activer · {profile.Name}"); item.Click += (_, _) => _vm.ActivateCommand.Execute(profile); }
        menu.Items.Add(new Forms.ToolStripSeparator()); menu.Items.Add("Ouvrir Profile Mode", null, (_, _) => Show()); menu.Items.Add("Quitter", null, (_, _) => System.Windows.Application.Current.Shutdown());
        var old = _icon.ContextMenuStrip; _icon.ContextMenuStrip = menu; old?.Dispose();
    }
    private void Show() { _window.Show(); _window.WindowState = WindowState.Normal; _window.Activate(); }
    public void Dispose() { _icon.Visible = false; _icon.Dispose(); }
    private static Icon LoadIcon() { var uri = new Uri("pack://application:,,,/Assets/profile-mode.ico"); var info = System.Windows.Application.GetResourceStream(uri); return info is null ? SystemIcons.Application : new Icon(info.Stream); }
}
