using Godot;

namespace ArpgBase.Players.Motions;

public readonly record struct HeroArmBend(Vector2 Shoulder, Vector2 Elbow, Vector2 Hand)
{
    private const float FullStretch = 0.995f;
    private const float ShortestReach = 0.001f;
    private const float ElbowTurnDistance = 12f;
    private const float PullBack = 0.6f;
    private const float PullOutward = 0.5f;
    private const float PullDown = 0.2f;
    private const float PullSharpness = 4f;

    public static HeroArmBend Reach(Vector2 shoulder, Vector2 target, float segment, float elbowSide)
    {
        var reach = (target - shoulder).LimitLength(segment * 2f * FullStretch);
        var distance = Mathf.Max(reach.Length(), ShortestReach);
        var height = Mathf.Sqrt(Mathf.Max(0f, segment * segment - distance * distance / 4f));
        var outward = new Vector2(-reach.Y, reach.X) / distance * elbowSide;
        return new HeroArmBend(shoulder, shoulder + reach / 2f + outward * height, shoulder + reach);
    }

    public static float FindPullElbowSide(Vector2 shoulder, Vector2 target, float aimAngle, HeroView view)
    {
        var reach = target - shoulder;
        var back = new Vector2(
            -Mathf.Cos(aimAngle) * PullBack - view.Front * PullOutward, -Mathf.Sin(aimAngle) * PullBack + PullDown);
        return Mathf.Clamp(reach.Cross(back) / Mathf.Max(1f, reach.Length()) * PullSharpness, -1f, 1f);
    }

    public static float FindLowElbowSide(Vector2 shoulder, Vector2 target)
    {
        return Mathf.Clamp((target.X - shoulder.X) / ElbowTurnDistance, -1f, 1f);
    }
}
