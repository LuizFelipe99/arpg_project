using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class FurnaceRingHazard(Vector2 center, float innerRadius, float outerRadius, float delay, float damage) : IHazard
{
    private const float BlazeSeconds = 0.35f;
    private const int ArcPoints = 64;

    private float _elapsedSeconds;
    private bool _hasStruck;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (!_hasStruck && _elapsedSeconds >= delay)
        {
            _hasStruck = true;
            field.HitPlayers(damage, 0f, player =>
            {
                var distance = player.GlobalPosition.DistanceTo(center);
                return distance > innerRadius && distance <= outerRadius;
            });
        }

        return _elapsedSeconds >= delay + BlazeSeconds;
    }

    public void Draw(HazardField field)
    {
        if (_hasStruck)
        {
            var opacity = 0.6f * (1f - (_elapsedSeconds - delay) / BlazeSeconds);
            DrawBand(field, outerRadius, new Color(BurningGroundHazard.FlameColor, opacity));
            return;
        }

        var progress = _elapsedSeconds / delay;
        DrawBand(field, outerRadius, new Color(HazardField.WarningColor, 0.15f));
        DrawBand(field, Mathf.Lerp(innerRadius, outerRadius, progress), new Color(HazardField.WarningColor, 0.25f));
        field.DrawArc(center, outerRadius, 0f, Mathf.Tau, ArcPoints, new Color(HazardField.WarningColor, 0.9f), 3f);
        if (innerRadius > 0f)
        {
            field.DrawCircle(center, innerRadius, new Color(HazardField.SafeColor, 0.18f));
            field.DrawArc(center, innerRadius, 0f, Mathf.Tau, ArcPoints, HazardField.SafeColor, 5f);
        }
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.FurnaceRing, [center], innerRadius, outerRadius, delay, damage);

    private void DrawBand(HazardField field, float reach, Color color)
    {
        var width = reach - innerRadius;
        if (width <= 0f)
        {
            return;
        }

        field.DrawArc(center, innerRadius + width / 2f, 0f, Mathf.Tau, ArcPoints, color, width);
    }
}
