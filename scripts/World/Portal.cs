using ArpgBase.Visuals;
using Godot;

namespace ArpgBase.World;

public partial class Portal : Interactable
{
    private const int SwirlCount = 4;

    private static readonly Color FrameColor = new(0.3f, 0.26f, 0.36f);

    [Export] private Color _portalColor = new(0.72f, 0.36f, 1f);

    public Color PortalColor => _portalColor;

    public void Paint(Color color)
    {
        _portalColor = color;
    }

    public override void _EnterTree()
    {
        base._EnterTree();
        Emissive.Register(this);
    }

    public override void _Draw()
    {
        DrawSetTransform(new Vector2(0f, -40f), 0f, new Vector2(0.68f, 1f));
        DrawCircle(Vector2.Zero, 56f, FrameColor.Darkened(0.4f));
        DrawCircle(Vector2.Zero, 52f, FrameColor);
        DrawCircle(Vector2.Zero, 43f, _portalColor.Darkened(0.72f));
        for (var swirlIndex = 0; swirlIndex < SwirlCount; swirlIndex++)
        {
            var radius = 10f + swirlIndex * 9f;
            var startAngle = ElapsedSeconds * (2.6f - swirlIndex * 0.4f) + swirlIndex;
            DrawArc(Vector2.Zero, radius, startAngle, startAngle + Mathf.Pi * 1.3f, 24,
                _portalColor.Lightened(0.12f * swirlIndex), 5f);
        }
    }
}
