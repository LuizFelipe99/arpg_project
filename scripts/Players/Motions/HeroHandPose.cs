using Godot;

namespace ArpgBase.Players.Motions;

public readonly record struct HeroHandPose(Vector2 Hand, float Angle, float Squash = 1f)
{
    public static HeroHandPose Blend(HeroHandPose from, HeroHandPose to, float ratio)
    {
        return new HeroHandPose(
            from.Hand.Lerp(to.Hand, ratio),
            Mathf.LerpAngle(from.Angle, to.Angle, ratio),
            Mathf.Lerp(from.Squash, to.Squash, ratio));
    }
}
