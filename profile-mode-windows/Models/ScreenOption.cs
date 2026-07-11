namespace profile_mode_windows.Models;

public sealed record ScreenOption(int Index, string Label, int Width, int Height)
{
    public override string ToString() => Label;
}
