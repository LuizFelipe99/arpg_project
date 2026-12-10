using Godot;

namespace ArpgBase.Items;

public partial class PotionDrop : Pickup
{
    private Color _glowColor;

    public void Initialize(PotionDefinition potion)
    {
        _glowColor = Color.FromHtml(potion.ColorHex);
        ShowIcon(potion.IconPath);
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 14f, new Color(_glowColor, 0.2f));
    }
}
