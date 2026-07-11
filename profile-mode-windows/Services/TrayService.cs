using System.Drawing;
using System.Windows;
using profile_mode_windows.ViewModels;
using Forms = System.Windows.Forms;

namespace profile_mode_windows.Services;

public sealed class TrayService : IDisposable
{
    private readonly Forms.NotifyIcon _icon = new() { Icon = LoadIcon(), Text = "Profile Mode", Visible = true };
    private readonly Window _window;
    private readonly MainViewModel _viewModel;
    private readonly Action _quit;

    public TrayService(Window window, MainViewModel viewModel, Action quit)
    {
        _window = window;
        _viewModel = viewModel;
        _quit = quit;
        _icon.DoubleClick += (_, _) => ShowWindow();
        Refresh();
    }

    public void Refresh()
    {
        var menu = new Forms.ContextMenuStrip();
        foreach (var profile in _viewModel.Profiles)
        {
            var item = new Forms.ToolStripMenuItem(profile.Name) { Checked = _viewModel.ActiveId == profile.Id };
            item.Click += (_, _) => _viewModel.ActivateCommand.Execute(profile);
            menu.Items.Add(item);
        }

        menu.Items.Add(new Forms.ToolStripSeparator());
        menu.Items.Add("Ouvrir Profile Mode", null, (_, _) => ShowWindow());
        menu.Items.Add("Quitter", null, (_, _) => _quit());
        var oldMenu = _icon.ContextMenuStrip;
        _icon.ContextMenuStrip = menu;
        oldMenu?.Dispose();
    }

    public void ShowReducedNotification()
    {
        _icon.BalloonTipTitle = "Profile Mode reste actif";
        _icon.BalloonTipText = "L’application a été réduite dans la zone de notification.";
        _icon.BalloonTipIcon = Forms.ToolTipIcon.Info;
        _icon.ShowBalloonTip(4000);
    }

    private void ShowWindow()
    {
        _window.Show();
        _window.WindowState = WindowState.Normal;
        _window.Activate();
    }

    public void Dispose()
    {
        _icon.Visible = false;
        _icon.Dispose();
    }

    private static Icon LoadIcon()
    {
        var uri = new Uri("pack://application:,,,/Assets/profile-mode.ico");
        var info = System.Windows.Application.GetResourceStream(uri);
        return info is null ? SystemIcons.Application : new Icon(info.Stream);
    }
}
