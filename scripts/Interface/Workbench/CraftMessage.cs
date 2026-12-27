using Godot;

namespace ArpgBase.Interface.Workbench;

public sealed record CraftMessage(string Text, Color Color)
{
    public static CraftMessage Hint(string text) => new(text, WorkbenchStyle.MutedColor);
    public static CraftMessage Explain(string text) => new(text, WorkbenchStyle.TextColor);
    public static CraftMessage Success(string text) => new(text, WorkbenchStyle.GainColor);
    public static CraftMessage Failure(string text) => new(text, WorkbenchStyle.LossColor);
}
