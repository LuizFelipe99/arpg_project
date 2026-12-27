using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroGrip(
    string Weapon,
    string HoldId,
    float X,
    float Y,
    float ArtAngle,
    float SupportDistance,
    float TipDistance,
    HeroBowString? String = null)
{
    public Vector2 Point => new(X, Y);

    public bool HasSupport => SupportDistance != 0f;

    public Transform2D PlaceArt(HeroHandPose pose, float scale)
    {
        var isMirrored = ArtAngle != 0f && Mathf.Cos(pose.Angle) >= 0f;
        var size = new Vector2(scale * pose.Squash, isMirrored ? -scale : scale);
        var inHand = new Transform2D(pose.Angle, size, 0f, pose.Hand);
        return inHand * new Transform2D(-Mathf.DegToRad(ArtAngle), Vector2.Zero) * new Transform2D(0f, -Point);
    }
}
