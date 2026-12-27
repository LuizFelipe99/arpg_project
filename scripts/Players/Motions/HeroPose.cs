using Godot;

namespace ArpgBase.Players.Motions;

public readonly record struct HeroPose(
    float Lean,
    float Forward,
    float Lift,
    float Stretch,
    float Turn,
    float Roll,
    float WeaponAngle,
    float WeaponReach,
    float WeaponRaise,
    float Draw = 0f,
    float Hold = 0f)
{
    private const float FullTurn = 360f;
    private const float HalfTurn = 180f;

    public static readonly HeroPose Rest = new(0f, 0f, 0f, 1f, 0f, 0f, 0f, 0f, 0f);

    public HeroPose Unwind()
    {
        return this with { Turn = WrapDegrees(Turn), Roll = WrapDegrees(Roll) };
    }

    public static HeroPose Blend(HeroPose from, HeroPose to, float ratio)
    {
        return new HeroPose(
            Mathf.Lerp(from.Lean, to.Lean, ratio),
            Mathf.Lerp(from.Forward, to.Forward, ratio),
            Mathf.Lerp(from.Lift, to.Lift, ratio),
            Mathf.Lerp(from.Stretch, to.Stretch, ratio),
            Mathf.Lerp(from.Turn, to.Turn, ratio),
            Mathf.Lerp(from.Roll, to.Roll, ratio),
            Mathf.Lerp(from.WeaponAngle, to.WeaponAngle, ratio),
            Mathf.Lerp(from.WeaponReach, to.WeaponReach, ratio),
            Mathf.Lerp(from.WeaponRaise, to.WeaponRaise, ratio),
            Mathf.Lerp(from.Draw, to.Draw, ratio),
            Mathf.Lerp(from.Hold, to.Hold, ratio));
    }

    private static float WrapDegrees(float degrees)
    {
        return Mathf.PosMod(degrees + HalfTurn, FullTurn) - HalfTurn;
    }
}
