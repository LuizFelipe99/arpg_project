using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class LineBlastHazard(
    Vector2 origin,
    Vector2 destination,
    float width,
    float delay,
    float damage,
    Color strikeColor) : IHazard
{
    private const float StrikeSeconds = 0.16f;

    private float _elapsedSeconds;
    private bool _hasStruck;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (!_hasStruck && _elapsedSeconds >= delay)
        {
            _hasStruck = true;
            field.HitPlayers(damage, 0f, player =>
                Geometry2D.GetClosestPointToSegment(player.GlobalPosition, origin, destination)
                    .DistanceTo(player.GlobalPosition) <= width / 2f);
        }

        return _elapsedSeconds >= delay + StrikeSeconds;
    }

    public void Draw(HazardField field)
    {
        if (_hasStruck)
        {
            var opacity = 1f - (_elapsedSeconds - delay) / StrikeSeconds;
            field.DrawLine(origin, destination, new Color(strikeColor, opacity * 0.9f), width);
            field.DrawLine(origin, destination, new Color(strikeColor.Lightened(0.6f), opacity), width * 0.4f);
            return;
        }

        var progress = _elapsedSeconds / delay;
        field.DrawLine(origin, destination, new Color(HazardField.WarningColor, 0.18f), width);
        field.DrawLine(origin, destination, new Color(HazardField.WarningColor, 0.32f), width * progress);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.LineBlast, [origin, destination], width, delay, damage) with { Tint = strikeColor };
}
