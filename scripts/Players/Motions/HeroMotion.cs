using Godot;

namespace ArpgBase.Players.Motions;

public sealed record HeroMotion(
    string Id,
    float Seconds,
    IReadOnlyList<HeroMotionKey> Keys,
    float LeapShare = 0f,
    float LeapHeight = 1f,
    float TurnsPerSecond = 0f,
    bool HasTrail = false,
    bool HasSigil = false,
    bool HasGlow = false,
    bool UsesShield = false)
{
    public bool IsWhirl => TurnsPerSecond > 0f;

    public bool IsLeap => LeapShare > 0f;

    public HeroPose Sample(float progress)
    {
        var nextIndex = 0;
        while (nextIndex < Keys.Count && Keys[nextIndex].At <= progress)
        {
            nextIndex++;
        }

        if (nextIndex == 0)
        {
            return Keys[0].Pose;
        }

        if (nextIndex == Keys.Count)
        {
            return Keys[^1].Pose;
        }

        var previous = Keys[nextIndex - 1];
        var next = Keys[nextIndex];
        var ratio = (progress - previous.At) / (next.At - previous.At);
        return HeroPose.Blend(previous.Pose, next.Pose, Soften(ratio, next.Ease));
    }

    private static float Soften(float ratio, MotionEase ease)
    {
        return ease switch
        {
            MotionEase.In => ratio * ratio,
            MotionEase.Out => 1f - (1f - ratio) * (1f - ratio),
            MotionEase.Linear => ratio,
            _ => Mathf.SmoothStep(0f, 1f, ratio)
        };
    }
}
