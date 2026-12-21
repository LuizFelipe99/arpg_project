using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class VoidPoolHazard(Vector2 position, float radius, float warningSeconds, float lifetimeSeconds, float tickDamage)
    : IHazard
{
    private const float TickSeconds = 0.5f;
    private const float FadeSeconds = 1f;

    public static readonly Color VoidColor = new(0.42f, 0.16f, 0.62f);
    private static readonly Color VoidCoreColor = new(0.08f, 0.02f, 0.12f);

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
            field.HitPlayers(tickDamage, 0.3f, player => player.GlobalPosition.DistanceTo(position) <= radius);
        }

        return ActiveSeconds >= lifetimeSeconds;
    }

    public void Draw(HazardField field)
    {
        if (ActiveSeconds < 0f)
        {
            var progress = _elapsedSeconds / warningSeconds;
            field.DrawCircle(position, radius * progress, new Color(VoidColor, 0.3f));
            field.DrawArc(position, radius, 0f, Mathf.Tau, 36, new Color(VoidColor, 0.95f), 3f);
            return;
        }

        var fade = Mathf.Clamp((lifetimeSeconds - ActiveSeconds) / FadeSeconds, 0f, 1f);
        var swirl = ActiveSeconds * 1.4f;
        field.DrawCircle(position, radius, new Color(VoidCoreColor, 0.82f * fade));
        field.DrawCircle(position, radius * 0.72f, new Color(VoidColor, 0.35f * fade));
        for (var armIndex = 0; armIndex < 3; armIndex++)
        {
            var startAngle = swirl + armIndex * Mathf.Tau / 3f;
            field.DrawArc(position, radius * 0.55f, startAngle, startAngle + 1.6f, 12, new Color(VoidColor.Lightened(0.3f), 0.7f * fade), 3f);
        }

        field.DrawArc(position, radius, 0f, Mathf.Tau, 36, new Color(VoidColor, 0.9f * fade), 3f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.VoidPool, [position], radius, warningSeconds, lifetimeSeconds, tickDamage);
}
