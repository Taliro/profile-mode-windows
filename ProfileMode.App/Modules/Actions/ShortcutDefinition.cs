namespace ProfileMode.Modules.Actions;

public sealed class ShortcutDefinition
{
    public ActionType Type { get; set; } = ActionType.Raccourci;
    public string Name { get; set; } = "Action";
    public string Path { get; set; } = "";
    public string Command { get; set; } = "";
    public string Arguments { get; set; } = "";
    public string WorkingDirectory { get; set; } = "";
    public int DelayMilliseconds { get; set; }
    public string Keys { get; set; } = "";
    public string ScriptDisplayName => System.IO.Path.GetFileName(Path);
}

public enum ActionType
{
    Raccourci,
    Script,
    Commande
}

