using Godot;

namespace ArpgBase.Items;

public partial class GoldDrop : Pickup
{
    private const string IconPath = "res://assets/sprites/gold.png";

    private static readonly Color GlowColor = new(1f, 0.8f, 0.3f, 0.2f);

    public override bool IsFetchedByCompanion => true;

    public override void _Ready()
    {
        ShowIcon(IconPath);
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 13f, GlowColor);
    }
}
