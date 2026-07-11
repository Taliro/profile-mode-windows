using System.IO;
using profile_mode_windows.Models;

namespace profile_mode_windows.Application.Profiles.Editing;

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

public sealed class ActionDefinitionEditorDelegator(IEnumerable<IActionDefinitionEditor> editors)
    : IActionDefinitionEditorDelegator
{
    private readonly IReadOnlyDictionary<ActionType, IActionDefinitionEditor> _editors =
        editors.ToDictionary(editor => editor.SupportedType);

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
        action.Keys = keys; action.Name = keys;
        return true;
    }
}

public sealed class ScriptFileActionEditor(IFilePickerService filePicker) : IActionDefinitionEditor
{
    public ActionType SupportedType => ActionType.Script;

    public ShortcutDefinition? Create()
    {
        var path = filePicker.SelectScript("");
        return path is null ? null : CreateDefinition(path);
    }

    public bool Edit(ShortcutDefinition action)
    {
        var path = filePicker.SelectScript(action.Path);
        if (path is null) return false;
        action.Path = path; action.Name = Path.GetFileNameWithoutExtension(path);
        return true;
    }

    private static ShortcutDefinition CreateDefinition(string path) => new()
    {
        Type = ActionType.Script, Name = Path.GetFileNameWithoutExtension(path), Path = path
    };
}

public sealed class CommandActionEditor(IPopupDialogService dialogs) : IActionDefinitionEditor
{
    public ActionType SupportedType => ActionType.Commande;

    public ShortcutDefinition? Create()
    {
        var command = dialogs.RequestCommand("");
        return command is null ? null : CreateDefinition(command);
    }

    public bool Edit(ShortcutDefinition action)
    {
        var command = dialogs.RequestCommand(action.Command);
        if (command is null) return false;
        action.Command = command; action.Name = BuildName(command);
        return true;
    }

    private static ShortcutDefinition CreateDefinition(string command) => new()
    {
        Type = ActionType.Commande, Name = BuildName(command), Command = command
    };

    private static string BuildName(string command) => command.Length <= 40 ? command : $"{command[..37]}…";
}
