using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroHold(string Id, float HandForward, float HandDown, float Angle, bool IsTwoHanded)
{
    private const float HandSway = 9f;
    private const float HandLift = 3f;
    private const float WeaponSway = 5f;
    private const float OutwardShift = 7f;
    private const float RaisedShift = 44f;
    private const float DepthRatio = 0.45f;
    private const float ArmShare = 0.45f;
    private const float BentStretch = 0.6f;
    private const float FullStretch = 0.84f;
    private const float TwoHandedStretch = 0.55f;
    private const float DepthLoss = 0.3f;
    private const float ReachRatio = 0.35f;
    private const float ShortestReach = 8f;
    private const float ChestRatio = 0.15f;
    private const float TwoHandedChestRatio = 0.55f;

    public HeroHandPose Rest(HeroShoulders shoulders, HeroView view, float swing)
    {
        var across = Mathf.Max(0f, view.Front) * view.Side * 2f;
        var drop = IsTwoHanded ? Mathf.Min(0f, view.Front) : view.Front;
        var forward = HandForward * (1f - 0.9f * across) - swing * HandSway;
        var hand = shoulders.Main + new Vector2(
            view.Side * forward - view.Front * OutwardShift,
            view.Front * DepthRatio * forward + HandDown - Mathf.Abs(swing) * HandLift);
        var rise = Mathf.DegToRad(Angle + swing * WeaponSway);
        var flat = Mathf.Cos(rise);
        var direction = new Vector2(
            flat * view.Side - view.Front * (0.1f + 0.3f * flat) - across * flat * 1.2f,
            Mathf.Sin(rise) + flat * drop * 0.4f);
        return new HeroHandPose(hand, direction.Angle());
    }

    public HeroHandPose Aim(HeroShoulders shoulders, HeroView view, HeroAim aim, float armLength)
    {
        var anchor = shoulders.Main.Lerp(shoulders.Off, IsTwoHanded ? TwoHandedChestRatio : ChestRatio);
        var armAngle = aim.Angle + aim.Offset * Mathf.Lerp(ArmShare, 1f, aim.Rise);
        var distance = Mathf.Clamp(armLength * FindStretch(aim) + aim.Reach * ReachRatio, ShortestReach, armLength);
        var depth = 1f - DepthLoss * Mathf.Abs(view.Front) * (1f - aim.Rise);
        var hand = anchor + Vector2.FromAngle(armAngle) * distance * new Vector2(1f, depth);
        return new HeroHandPose(hand + Vector2.Left * FindOutwardShift(view, aim), aim.Angle + aim.Offset);
    }

    private float FindOutwardShift(HeroView view, HeroAim aim)
    {
        return IsTwoHanded ? 0f : view.Front * OutwardShift + (view.Front - view.Side) * RaisedShift * aim.Rise;
    }

    private float FindStretch(HeroAim aim)
    {
        if (IsTwoHanded)
        {
            return TwoHandedStretch;
        }

        var facing = Mathf.Lerp(Mathf.Max(0f, Mathf.Cos(aim.Offset)), 1f, aim.Rise);
        return Mathf.Lerp(BentStretch, FullStretch, facing);
    }
}
