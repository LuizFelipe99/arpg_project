using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class WhirlpoolHazard(Vector2 center, float duration, float pullSpeed, Color color) : IHazard
{
    private const int StreakCount = 14;
    private const float OuterRadius = 330f;
    private const float InnerRadius = 70f;
    private const float StreakLength = 46f;
    private const float CyclesPerSecond = 1f;

    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        field.PullPlayers(player => player.GlobalPosition.DirectionTo(center) * pullSpeed);
        return _elapsedSeconds >= duration;
    }

    public void Draw(HazardField field)
    {
        for (var streakIndex = 0; streakIndex < StreakCount; streakIndex++)
        {
            var progress = Mathf.PosMod(_elapsedSeconds * CyclesPerSecond + streakIndex * 0.37f, 1f);
            var direction = Vector2.FromAngle(Mathf.Tau * streakIndex / StreakCount + progress * 0.5f);
            var distance = Mathf.Lerp(OuterRadius, InnerRadius, progress);
            var opacity = 0.55f * Mathf.Sin(progress * Mathf.Pi);
            field.DrawLine(
                center + direction * distance, center + direction * (distance + StreakLength), new Color(color, opacity), 4f);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Whirlpool, [center], duration, pullSpeed) with { Tint = color };
}
