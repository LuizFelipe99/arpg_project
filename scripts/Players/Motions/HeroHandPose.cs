using Godot;

namespace ArpgBase.Players.Motions;

public readonly record struct HeroHandPose(Vector2 Hand, float Angle)
{
    public static HeroHandPose Blend(HeroHandPose from, HeroHandPose to, float ratio)
    {
        return new HeroHandPose(from.Hand.Lerp(to.Hand, ratio), Mathf.LerpAngle(from.Angle, to.Angle, ratio));
    }
}
