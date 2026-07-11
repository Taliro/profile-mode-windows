using System.IO;
using System.Collections.ObjectModel;
using profile_mode_windows.Models;
using Forms = System.Windows.Forms;

namespace profile_mode_windows.Services;

public interface IProfileCloneService
{
    ProfileDefinition Clone(ProfileDefinition profile);
}

public sealed class ProfileCloneService : IProfileCloneService
{
    public ProfileDefinition Clone(ProfileDefinition profile) => new()
    {
        Id = profile.Id,
        Name = profile.Name,
        Description = profile.Description,
        AccentColor = profile.AccentColor,
        Hotkey = profile.Hotkey,
        Applications = new ObservableCollection<ApplicationDefinition>(profile.Applications.Select(CloneApplication)),
        Shortcuts = new ObservableCollection<ShortcutDefinition>(profile.Shortcuts.Select(CloneAction))
    };

    private static ApplicationDefinition CloneApplication(ApplicationDefinition application) => new()
    {
        Path = application.Path, Arguments = application.Arguments, Screen = application.Screen,
        X = application.X, Y = application.Y, Width = application.Width, Height = application.Height,
        Layout = application.Layout
    };

    private static ShortcutDefinition CloneAction(ShortcutDefinition action) => new()
    {
        Type = action.Type, Name = action.Name, Path = action.Path, Command = action.Command,
        Keys = action.Keys, Arguments = action.Arguments, WorkingDirectory = action.WorkingDirectory,
        DelayMilliseconds = action.DelayMilliseconds
    };
}

public interface IScreenCatalog
{
    IReadOnlyList<ScreenOption> GetScreens();
}

public sealed class ScreenCatalog : IScreenCatalog
{
    public IReadOnlyList<ScreenOption> GetScreens() => Forms.Screen.AllScreens.Select((screen, index) =>
    {
        var area = screen.WorkingArea;
        var suffix = screen.Primary ? " · Principal" : "";
        return new ScreenOption(index, $"Écran {index + 1} · {area.Width} × {area.Height}{suffix}", area.Width, area.Height);
    }).ToList();
}

public interface IWindowLayoutService
{
    void Apply(ApplicationDefinition application, ScreenOption screen, string layout);
}

public sealed class WindowLayoutService : IWindowLayoutService
{
    private readonly IReadOnlyDictionary<string, Action<ApplicationDefinition, ScreenOption>> _strategies =
        new Dictionary<string, Action<ApplicationDefinition, ScreenOption>>(StringComparer.OrdinalIgnoreCase)
        {
            ["Moitié gauche"] = (app, screen) => app.Width = screen.Width / 2,
            ["Moitié droite"] = (app, screen) => { app.X = screen.Width / 2; app.Width = screen.Width - app.X; },
            ["Deux tiers"] = (app, screen) => app.Width = screen.Width * 2 / 3,
            ["Tiers droit"] = (app, screen) => { app.X = screen.Width * 2 / 3; app.Width = screen.Width - app.X; },
            ["Haut gauche"] = (app, screen) => { app.Width = screen.Width / 2; app.Height = screen.Height / 2; },
            ["Haut droit"] = (app, screen) => { app.X = screen.Width / 2; app.Width = screen.Width - app.X; app.Height = screen.Height / 2; },
            ["Bas gauche"] = (app, screen) => { app.Y = screen.Height / 2; app.Width = screen.Width / 2; app.Height = screen.Height - app.Y; },
            ["Bas droit"] = (app, screen) => { app.X = screen.Width / 2; app.Y = screen.Height / 2; app.Width = screen.Width - app.X; app.Height = screen.Height - app.Y; }
        };

    public void Apply(ApplicationDefinition application, ScreenOption screen, string layout)
    {
        application.X = 0;
        application.Y = 0;
        application.Width = screen.Width;
        application.Height = screen.Height;
        application.Layout = layout;
        if (_strategies.TryGetValue(layout, out var strategy)) strategy(application, screen);
    }
}

public interface IActionDefinitionEditor
{
    ActionType SupportedType { get; }
    ShortcutDefinition? Create();
    bool Edit(ShortcutDefinition action);
}

public interface IActionDefinitionEditorDelegator
{
    ShortcutDefinition? Create(ActionType type);
    bool Edit(ShortcutDefinition action);
}

public sealed class ActionDefinitionEditorDelegator(IEnumerable<IActionDefinitionEditor> editors) : IActionDefinitionEditorDelegator
{
    private readonly IReadOnlyDictionary<ActionType, IActionDefinitionEditor> _editors = editors.ToDictionary(editor => editor.SupportedType);
    public ShortcutDefinition? Create(ActionType type) => Resolve(type).Create();
    public bool Edit(ShortcutDefinition action) => Resolve(action.Type).Edit(action);
    private IActionDefinitionEditor Resolve(ActionType type) => _editors.TryGetValue(type, out var editor)
        ? editor
        : throw new NotSupportedException($"Aucun éditeur pour le type {type}.");
}

public sealed class HotkeyActionEditor(IPopupDialogService dialogs) : IActionDefinitionEditor
{
    public ActionType SupportedType => ActionType.Raccourci;
    public ShortcutDefinition? Create()
    {
        var keys = dialogs.CaptureHotkey();
        return keys is null ? null : new ShortcutDefinition { Type = SupportedType, Name = keys, Keys = keys };
    }
    public bool Edit(ShortcutDefinition action)
    {
        var keys = dialogs.CaptureHotkey();
        if (keys is null) return false;
        action.Keys = keys;
        action.Name = keys;
        return true;
    }
}

public sealed class ScriptFileActionEditor : IActionDefinitionEditor
{
    public ActionType SupportedType => ActionType.Script;
    public ShortcutDefinition? Create()
    {
        var path = SelectFile("");
        return path is null ? null : new ShortcutDefinition { Type = SupportedType, Name = Path.GetFileNameWithoutExtension(path), Path = path };
    }
    public bool Edit(ShortcutDefinition action)
    {
        var path = SelectFile(action.Path);
        if (path is null) return false;
        action.Path = path;
        action.Name = Path.GetFileNameWithoutExtension(path);
        return true;
    }
    private static string? SelectFile(string currentPath)
    {
        var dialog = new Microsoft.Win32.OpenFileDialog { Filter = "Scripts|*.ps1;*.bat;*.cmd|Tous les fichiers|*.*", FileName = currentPath };
        return dialog.ShowDialog() == true ? dialog.FileName : null;
    }
}

public sealed class CommandActionEditor(IPopupDialogService dialogs) : IActionDefinitionEditor
{
    public ActionType SupportedType => ActionType.Commande;

    public ShortcutDefinition? Create()
    {
        var command = dialogs.RequestCommand("");
        return command is null
            ? null
            : new ShortcutDefinition { Type = SupportedType, Name = BuildName(command), Command = command };
    }

    public bool Edit(ShortcutDefinition action)
    {
        var command = dialogs.RequestCommand(action.Command);
        if (command is null) return false;
        action.Command = command;
        action.Name = BuildName(command);
        return true;
    }

    private static string BuildName(string command) => command.Length <= 40 ? command : $"{command[..37]}…";
}
