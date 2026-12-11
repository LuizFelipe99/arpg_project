using Godot;

namespace ArpgBase.Items;

public partial class EssenceDrop : Pickup
{
    private const float IconSize = 30f;

    private Color _glowColor;

    public void Initialize(EssenceDefinition essence)
    {
        _glowColor = Color.FromHtml(essence.ColorHex);
        ShowDetailedIcon(essence.IconPath, IconSize);
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 16f, new Color(_glowColor, 0.22f));
        DrawArc(Vector2.Zero, 16f, 0f, Mathf.Tau, 24, new Color(_glowColor, 0.65f), 1.5f);
    }
}
