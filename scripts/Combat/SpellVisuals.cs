using ArpgBase.Core;
using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.Combat;

public sealed class SpellVisuals(SpellBrightnessRules rules, VisualRules visualRules)
{
    private const string GroupName = "spell_visuals";

    private Color Tint => Brighten(rules.CreateTint(GameSettings.SpellBrightness), VisualQuality.FindEmission(visualRules));

    public void Register(CanvasItem item)
    {
        item.AddToGroup(GroupName);
        item.Modulate = Tint;
    }

    public void Refresh(SceneTree tree)
    {
        tree.SetGroup(GroupName, "modulate", Tint);
    }

    private static Color Brighten(Color tint, float emission)
    {
        return new Color(tint.R * emission, tint.G * emission, tint.B * emission, tint.A);
    }
}
