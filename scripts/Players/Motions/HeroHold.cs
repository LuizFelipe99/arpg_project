using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroHold(
    string Id,
    float HandForward,
    float HandDown,
    float Angle,
    bool IsTwoHanded,
    bool IsUpright = false,
    bool IsOffHanded = false)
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
    private const float UprightReachRatio = 0.6f;
    private const float UprightLean = 0.95f;
    private const float UprightOutward = 0.25f;
    private const float UprightHeight = 0.9f;
    private const float UprightDrop = 0.3f;
    private const float UprightSwing = 0.65f;
    private const float UprightSwingLoss = 0.7f;
    private const float BowStretch = 0.98f;
    private const float BowDrop = -11f;
    private const float BowShoulderShift = 11f;
    private const float BowBackShift = 0.8f;
    private const float ChestRatio = 0.15f;
    private const float TwoHandedChestRatio = 0.55f;

    private float Outward => IsOffHanded ? -1f : 1f;

    public Vector2 FindShoulder(HeroShoulders shoulders) => IsOffHanded ? shoulders.Off : shoulders.Main;

    public HeroShoulders TurnShoulders(HeroShoulders shoulders, HeroAim aim, float engagement)
    {
        if (!IsOffHanded)
        {
            return shoulders;
        }

        var shift = Vector2.Right * Mathf.Cos(aim.Angle + aim.Offset) * BowShoulderShift * engagement;
        return new HeroShoulders(shoulders.Main - shift * BowBackShift, shoulders.Off + shift);
    }

    public HeroHandPose Rest(HeroShoulders shoulders, HeroView view, float swing)
    {
        var across = IsOffHanded ? 0f : Mathf.Max(0f, view.Front) * view.Side * 2f;
        var drop = IsTwoHanded ? Mathf.Min(0f, view.Front) : view.Front;
        var forward = HandForward * (1f - 0.9f * across) - swing * HandSway * Outward;
        var hand = FindShoulder(shoulders) + new Vector2(
            view.Side * forward - view.Front * Outward * OutwardShift,
            view.Front * DepthRatio * forward + HandDown - Mathf.Abs(swing) * HandLift);
        var rise = Mathf.DegToRad(Angle + swing * WeaponSway);
        var flat = Mathf.Cos(rise);
        var direction = new Vector2(
            flat * view.Side - view.Front * Outward * (0.1f + 0.3f * flat) - across * flat * 1.2f,
            Mathf.Sin(rise) + flat * drop * 0.4f);
        return new HeroHandPose(hand, direction.Angle());
    }

    public HeroHandPose Aim(HeroShoulders shoulders, HeroView view, HeroAim aim, float armLength)
    {
        if (IsOffHanded)
        {
            return AimBow(shoulders, view, aim, armLength);
        }

        var anchor = shoulders.Main.Lerp(shoulders.Off, IsTwoHanded ? TwoHandedChestRatio : ChestRatio);
        var armAngle = aim.Angle + aim.Offset * Mathf.Lerp(ArmShare, 1f, aim.Rise);
        var distance = Mathf.Clamp(armLength * FindStretch(aim) + aim.Reach * (IsUpright ? UprightReachRatio : ReachRatio), ShortestReach, armLength);
        var depth = 1f - DepthLoss * Mathf.Abs(view.Front) * (1f - aim.Rise);
        var hand = anchor + Vector2.FromAngle(armAngle) * distance * new Vector2(1f, depth);
        return new HeroHandPose(hand + Vector2.Left * FindOutwardShift(view, aim), FindWeaponAngle(view, aim));
    }

    private static HeroHandPose AimBow(HeroShoulders shoulders, HeroView view, HeroAim aim, float armLength)
    {
        var angle = aim.Angle + aim.Offset;
        var depth = 1f - DepthLoss * Mathf.Abs(view.Front) * (1f - aim.Rise);
        var anchor = shoulders.Off.Lerp(shoulders.Main, ChestRatio) + Vector2.Down * BowDrop;
        return new HeroHandPose(
            anchor + Vector2.FromAngle(angle) * armLength * BowStretch * new Vector2(1f, depth), angle);
    }

    private float FindWeaponAngle(HeroView view, HeroAim aim)
    {
        if (!IsUpright)
        {
            return aim.Angle + aim.Offset;
        }

        var up = Vector2.Up.Angle();
        var swing = aim.Offset - Mathf.AngleDifference(aim.Angle, up) * aim.Rise;
        var lean = new Vector2(
            Mathf.Cos(aim.Angle) * UprightLean - Mathf.Pow(view.Front, 3f) * UprightOutward,
            Mathf.Sin(aim.Angle) * UprightDrop - UprightHeight).Angle();
        var share = UprightSwing * (1f - UprightSwingLoss * Mathf.Abs(view.Front));
        return Mathf.LerpAngle(lean, up, aim.Rise) + swing * share;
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
