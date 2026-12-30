using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class WhiteoutHazard(float durationSeconds) : IHazard
{
    public const float WarningSeconds = 1.6f;

    private const float FadeSeconds = 0.8f;
    private const float MaximumOpacity = 0.3f;
    private const float FlakeSpacing = 120f;
    private const float FlakeSpeed = 260f;

    private static readonly Color SnowColor = new(0.78f, 0.88f, 1f);

    private float _elapsedSeconds;

    private float Strength =>
        Mathf.Clamp((_elapsedSeconds - WarningSeconds) / FadeSeconds, 0f, 1f)
        * Mathf.Clamp((WarningSeconds + durationSeconds - _elapsedSeconds) / FadeSeconds, 0f, 1f);

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        var hasEnded = _elapsedSeconds >= WarningSeconds + durationSeconds;
        field.IsWhiteout = !hasEnded && _elapsedSeconds >= WarningSeconds;
        return hasEnded;
    }

    public void Draw(HazardField field)
    {
        var strength = Strength;
        if (strength <= 0f)
        {
            return;
        }

        var bounds = field.Layout.Bounds;
        field.DrawRect(bounds, new Color(SnowColor, MaximumOpacity * strength));
        var drift = Mathf.PosMod(_elapsedSeconds * FlakeSpeed, FlakeSpacing);
        for (var x = bounds.Position.X; x < bounds.End.X; x += FlakeSpacing)
        {
            for (var y = bounds.Position.Y; y < bounds.End.Y; y += FlakeSpacing)
            {
                var flake = new Vector2(x + drift + y % 73f, y + drift * 0.45f + x % 59f);
                field.DrawLine(flake, flake - new Vector2(26f, 12f), new Color(1f, 1f, 1f, 0.55f * strength), 2.5f);
            }
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Whiteout, [], durationSeconds);
}
