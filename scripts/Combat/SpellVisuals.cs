using ArpgBase.Core;
using Godot;

namespace ArpgBase.Combat;

public sealed class SpellVisuals(SpellBrightnessRules rules)
{
    private const string GroupName = "spell_visuals";

    private Color Tint => rules.CreateTint(GameSettings.SpellBrightness);

    public void Register(CanvasItem item)
    {
        item.AddToGroup(GroupName);
        item.Modulate = Tint;
    }

    public void Refresh(SceneTree tree)
    {
        tree.SetGroup(GroupName, "modulate", Tint);
    }
}
