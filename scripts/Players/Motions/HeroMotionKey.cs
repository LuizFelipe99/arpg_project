namespace ArpgBase.Players.Motions;

public enum MotionEase
{
    InOut,
    In,
    Out,
    Linear
}

public sealed record HeroMotionKey(
    float At,
    float Lean = 0f,
    float Forward = 0f,
    float Lift = 0f,
    float Stretch = 1f,
    float Turn = 0f,
    float Roll = 0f,
    float WeaponAngle = 0f,
    float WeaponReach = 0f,
    float WeaponRaise = 0f,
    float Draw = 0f,
    float Hold = 0f,
    MotionEase Ease = MotionEase.InOut)
{
    public HeroPose Pose => new(Lean, Forward, Lift, Stretch, Turn, Roll, WeaponAngle, WeaponReach, WeaponRaise, Draw, Hold);
}
