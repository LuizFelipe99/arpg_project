using ArpgBase.Interface.Theming;
using Godot;

namespace ArpgBase.Interface;

public partial class EquipmentSilhouette : Control
{
    private const float LimbWidth = 22f;

    private static readonly Color SilhouetteColor = InterfacePalette.Steel with { A = 0.3f };
    private static readonly Vector2 HeadCenter = new(214f, 38f);
    private static readonly Vector2[] TorsoOutline =
    [
        new(166f, 82f), new(262f, 82f), new(246f, 204f), new(182f, 204f)
    ];

    private static readonly (Vector2 From, Vector2 To)[] Limbs =
    [
        (new(172f, 90f), new(146f, 196f)),
        (new(256f, 90f), new(282f, 196f)),
        (new(194f, 200f), new(176f, 272f)),
        (new(234f, 200f), new(252f, 272f))
    ];

    public override void _Ready()
    {
        MouseFilter = MouseFilterEnum.Ignore;
        SetAnchorsPreset(LayoutPreset.FullRect);
    }

    public override void _Draw()
    {
        DrawCircle(HeadCenter, 26f, SilhouetteColor);
        DrawColoredPolygon(TorsoOutline, SilhouetteColor);
        foreach (var (from, to) in Limbs)
        {
            DrawLine(from, to, SilhouetteColor, LimbWidth, true);
        }
    }
}
