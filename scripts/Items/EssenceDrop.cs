using Godot;

namespace ArpgBase.Items;

public partial class EssenceDrop : Pickup
{
    private const float IconSize = 30f;

    private Color _glowColor;

    public override bool IsFetchedByCompanion => true;

    public void Initialize(EssenceDefinition essence)
    {
        Initialize(essence.IconPath, essence.ColorHex);
    }

    public void Initialize(string iconPath, string colorHex)
    {
        _glowColor = Color.FromHtml(colorHex);
        ShowDetailedIcon(iconPath, IconSize);
    }

    public override void _Draw()
    {
        DrawCircle(Vector2.Zero, 16f, new Color(_glowColor, 0.22f));
        DrawArc(Vector2.Zero, 16f, 0f, Mathf.Tau, 24, new Color(_glowColor, 0.65f), 1.5f);
    }
}
