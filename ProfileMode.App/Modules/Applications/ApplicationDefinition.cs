namespace ProfileMode.Modules.Applications;

public sealed class ApplicationDefinition
{
    public string Path { get; set; } = "";
    public string DisplayName => System.IO.Path.GetFileName(Path);
    public string Arguments { get; set; } = "";
    public int Screen { get; set; }
    public int X { get; set; }
    public int Y { get; set; }
    public int Width { get; set; } = 1100;
    public int Height { get; set; } = 750;
    public string Layout { get; set; } = "Personnalisé";
}

