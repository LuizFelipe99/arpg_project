using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class BurningGroundHazard(
    IReadOnlyList<Vector2> spots, float radius, float warningSeconds, float lifetimeSeconds, float tickDamage) : IHazard
{
    private const float TickSeconds = 0.5f;
    private const float FadeSeconds = 0.8f;
    private const float FlickerSpeed = 7f;

    public static readonly Color FlameColor = new(1f, 0.42f, 0.1f);
    private static readonly Color CharColor = new(0.16f, 0.05f, 0.03f);

    private float _elapsedSeconds;
    private float _secondsUntilTick;

    private float ActiveSeconds => _elapsedSeconds - warningSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (ActiveSeconds < 0f)
        {
            return false;
        }

        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick <= 0f)
        {
            _secondsUntilTick = TickSeconds;
            field.HitPlayers(tickDamage, 0f, player =>
                spots.Any(spot => spot.DistanceTo(player.GlobalPosition) <= radius));
        }

        return ActiveSeconds >= lifetimeSeconds;
    }

    public void Draw(HazardField field)
    {
        var isWarning = ActiveSeconds < 0f;
        var fade = Mathf.Clamp((lifetimeSeconds - ActiveSeconds) / FadeSeconds, 0f, 1f);
        for (var spotIndex = 0; spotIndex < spots.Count; spotIndex++)
        {
            if (isWarning)
            {
                field.DrawCircle(spots[spotIndex], radius, new Color(HazardField.WarningColor, 0.22f));
                continue;
            }

            var flicker = 0.85f + 0.15f * Mathf.Sin(_elapsedSeconds * FlickerSpeed + spotIndex * 1.7f);
            field.DrawCircle(spots[spotIndex], radius, new Color(CharColor, 0.6f * fade));
            field.DrawCircle(spots[spotIndex], radius * 0.78f * flicker, new Color(FlameColor, 0.5f * fade));
            field.DrawCircle(spots[spotIndex], radius * 0.38f * flicker, new Color(FlameColor.Lightened(0.5f), 0.55f * fade));
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.BurningGround, [.. spots], radius, warningSeconds, lifetimeSeconds, tickDamage);
}
