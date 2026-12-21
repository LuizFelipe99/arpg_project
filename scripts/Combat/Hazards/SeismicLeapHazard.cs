using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class SeismicLeapHazard(
    Vector2 landing,
    float impactRadius,
    float quakeRadius,
    float delay,
    float damage,
    float paralysisSeconds) : IHazard
{
    private const float QuakeDamageRatio = 0.3f;
    private const float QuakeParalysisRatio = 0.6f;
    private const float CrackLingerSeconds = 1.4f;
    private const int CrackCount = 9;

    private static readonly Color QuakeColor = new(0.86f, 0.62f, 0.32f);
    private static readonly Color CrackColor = new(0.16f, 0.1f, 0.08f);

    private float _elapsedSeconds;
    private bool _hasLanded;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        if (!_hasLanded)
        {
            Land(field);
        }

        return _elapsedSeconds >= delay + CrackLingerSeconds;
    }

    private void Land(HazardField field)
    {
        _hasLanded = true;
        field.Effects.EmitBurst(landing, HazardField.RockDustColor, 26, quakeRadius * 2.4f);
        field.StrikeAndParalyzePlayers(damage, paralysisSeconds, player => player.GlobalPosition.DistanceTo(landing) <= impactRadius);
        field.StrikeAndParalyzePlayers(
            damage * QuakeDamageRatio,
            paralysisSeconds * QuakeParalysisRatio,
            player => player.GlobalPosition.DistanceTo(landing) is var distance && distance > impactRadius && distance <= quakeRadius);
    }

    public void Draw(HazardField field)
    {
        if (_hasLanded)
        {
            DrawCracks(field, 1f - (_elapsedSeconds - delay) / CrackLingerSeconds);
            return;
        }

        var progress = Mathf.Clamp(_elapsedSeconds / delay, 0f, 1f);
        field.DrawCircle(landing, quakeRadius, new Color(QuakeColor, 0.08f + 0.08f * progress));
        DrawDashedRing(field, quakeRadius, new Color(QuakeColor, 0.9f));
        field.DrawCircle(landing, impactRadius, new Color(HazardField.WarningColor, 0.18f));
        field.DrawCircle(landing, impactRadius * progress, new Color(HazardField.WarningColor, 0.32f));
        field.DrawArc(landing, impactRadius, 0f, Mathf.Tau, 40, new Color(HazardField.WarningColor, 0.95f), 3f);
        DrawCracks(field, progress * 0.6f);
    }

    private void DrawDashedRing(HazardField field, float radius, Color color)
    {
        const int dashCount = 24;
        for (var dashIndex = 0; dashIndex < dashCount; dashIndex++)
        {
            var startAngle = Mathf.Tau * dashIndex / dashCount;
            field.DrawArc(landing, radius, startAngle, startAngle + Mathf.Tau / dashCount * 0.6f, 6, color, 3f);
        }
    }

    private void DrawCracks(HazardField field, float opacity)
    {
        var color = new Color(CrackColor, Mathf.Clamp(opacity, 0f, 1f) * 0.85f);
        for (var crackIndex = 0; crackIndex < CrackCount; crackIndex++)
        {
            var angle = Mathf.Tau * crackIndex / CrackCount + crackIndex * 0.37f;
            var bend = Vector2.FromAngle(angle + 0.35f * (crackIndex % 2 == 0 ? 1f : -1f));
            var middle = landing + Vector2.FromAngle(angle) * impactRadius * 0.7f;
            var end = middle + bend * (quakeRadius - impactRadius * 0.7f) * 0.9f;
            field.DrawLine(landing, middle, color, 4f);
            field.DrawLine(middle, end, color, 3f);
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.SeismicLeap, [landing], impactRadius, quakeRadius, delay, damage, paralysisSeconds);
}
