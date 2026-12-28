using ArpgBase.Players.Motions;
using Godot;

namespace ArpgBase.Players;

public partial class HeroArm : Node2D
{
    private const int ArtCellCount = 4;
    private const int ForearmCell = 2;
    private const int HandCell = 3;

    private static readonly Vector2 JointOffset = new(-48f, -24f);

    private readonly Sprite2D _upper;
    private readonly Sprite2D _forearm = CreatePart(ForearmCell, JointOffset);
    private readonly Sprite2D _hand = new() { Hframes = ArtCellCount, Frame = HandCell };

    public HeroArm()
        : this(0)
    {
    }

    public HeroArm(int upperCell)
    {
        _upper = CreatePart(upperCell, JointOffset);
        AddChild(_upper);
        AddChild(_forearm);
        AddChild(Weapon);
        AddChild(_hand);
        AddChild(Shield);
    }

    public Sprite2D Weapon { get; } = new() { Centered = false, Visible = false };

    public Sprite2D Shield { get; } = new() { Visible = false };

    public HeroArmBend CurrentBend { get; private set; }

    public void ShowOnlyShoulder()
    {
        _forearm.Visible = false;
        _hand.Visible = false;
    }

    public void CopyShoulder(HeroArm arm)
    {
        _upper.Frame = arm._upper.Frame;
        Bend(arm.CurrentBend, 0f);
    }

    public void HideShoulder(bool isHidden)
    {
        _upper.Visible = !isHidden;
    }

    public void Wear(Texture2D armsTexture)
    {
        _upper.Texture = armsTexture;
        _forearm.Texture = armsTexture;
        _hand.Texture = armsTexture;
    }

    public void Bend(HeroArmBend bend, float handAngle)
    {
        CurrentBend = bend;
        PlaceLimb(_upper, bend.Shoulder, bend.Elbow);
        PlaceLimb(_forearm, bend.Elbow, bend.Hand);
        _hand.Position = bend.Hand;
        _hand.Rotation = handAngle;
        Shield.Position = bend.Hand;
    }

    private static void PlaceLimb(Node2D limb, Vector2 start, Vector2 end)
    {
        limb.Position = start;
        limb.Rotation = (end - start).Angle() - Mathf.Pi / 2f;
    }

    private static Sprite2D CreatePart(int cell, Vector2 offset)
    {
        return new Sprite2D { Hframes = ArtCellCount, Frame = cell, Centered = false, Offset = offset };
    }
}
