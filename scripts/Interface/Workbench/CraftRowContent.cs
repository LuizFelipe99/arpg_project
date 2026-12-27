using ArpgBase.Items;
using Godot;

namespace ArpgBase.Interface.Workbench;

public sealed record CraftRowContent(string Text)
{
    public string Caption { get; init; } = string.Empty;
    public string Tag { get; init; } = string.Empty;
    public Color TagColor { get; init; } = WorkbenchStyle.MutedColor;
    public Color TextColor { get; init; } = WorkbenchStyle.TextColor;
    public float? Quality { get; init; }
    public StatType? ChoosableStat { get; init; }
    public bool IsChosen { get; init; }
    public string? IconPath { get; init; }
}
