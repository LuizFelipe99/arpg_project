using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroHold(string Id, float HandForward, float HandDown, float Angle, bool IsTwoHanded)
{
    private const float HandSway = 9f;
    private const float HandLift = 3f;
    private const float WeaponSway = 5f;
    private const float OutwardShift = 7f;
    private const float DepthRatio = 0.45f;
    private const float AimedStretch = 0.76f;
    private const float AimedTwoHandedStretch = 0.5f;
    private const float ReachRatio = 0.35f;
    private const float ShortestReach = 8f;
    private const float ChestRatio = 0.7f;

    public HeroHandPose Rest(HeroShoulders shoulders, HeroView view, float swing)
    {
        var across = IsTwoHanded ? 0f : Mathf.Max(0f, view.Front) * view.Side * 2f;
        var forward = HandForward * (1f - 0.9f * across) - swing * HandSway;
        var hand = shoulders.Main + new Vector2(
            view.Side * forward - view.Front * OutwardShift,
            view.Front * DepthRatio * forward + HandDown - Mathf.Abs(swing) * HandLift);
        var rise = Mathf.DegToRad(Angle + swing * WeaponSway);
        var flat = Mathf.Cos(rise);
        var direction = new Vector2(
            flat * view.Side - view.Front * (0.1f + 0.3f * flat) - across * flat * 1.2f,
            Mathf.Sin(rise) + flat * view.Front * 0.4f);
        return new HeroHandPose(hand, direction.Angle());
    }

    public HeroHandPose Aim(HeroShoulders shoulders, float angle, float reach, float armLength)
    {
        var anchor = IsTwoHanded
            ? shoulders.Main.Lerp((shoulders.Main + shoulders.Off) / 2f, ChestRatio)
            : shoulders.Main;
        var stretch = armLength * (IsTwoHanded ? AimedTwoHandedStretch : AimedStretch) + reach * ReachRatio;
        var distance = Mathf.Clamp(stretch, ShortestReach, armLength);
        return new HeroHandPose(anchor + Vector2.FromAngle(angle) * distance, angle);
    }
}
