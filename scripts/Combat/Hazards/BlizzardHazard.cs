using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class BlizzardHazard(IReadOnlyList<Vector2> route, float shelterRadius, float damage) : IHazard
{
    private const float WarningSeconds = 2.6f;
    private const float StormSeconds = 8f;
    private const float ShelterSpeed = 105f;
    private const float DamageInterval = 0.6f;
    private const float ArrivalDistance = 6f;

    private static readonly Color StormColor = new(0.72f, 0.86f, 1f);

    private Vector2 _shelterPosition = route[0];
    private float _elapsedSeconds;
    private float _timeUntilDamage = DamageInterval;
    private int _routeIndex = 1;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < WarningSeconds)
        {
            return false;
        }

        MoveShelter(elapsedSeconds);
        _timeUntilDamage -= elapsedSeconds;
        if (_timeUntilDamage <= 0f)
        {
            _timeUntilDamage = DamageInterval;
            field.HitPlayers(damage, 0f, player =>
                player.GlobalPosition.DistanceTo(_shelterPosition) > shelterRadius);
        }

        return _elapsedSeconds >= WarningSeconds + StormSeconds;
    }

    public void Draw(HazardField field)
    {
        var intensity = Mathf.Min(1f, _elapsedSeconds / WarningSeconds);
        field.DrawRect(field.Layout.Bounds, new Color(StormColor, 0.34f * intensity));
        field.DrawCircle(_shelterPosition, shelterRadius, new Color(HazardField.SafeColor, 0.3f));
        field.DrawArc(_shelterPosition, shelterRadius, 0f, Mathf.Tau, 56, HazardField.SafeColor, 5f);
    }

    private void MoveShelter(float elapsedSeconds)
    {
        var destination = route[_routeIndex % route.Count];
        _shelterPosition = _shelterPosition.MoveToward(destination, ShelterSpeed * elapsedSeconds);
        if (_shelterPosition.DistanceTo(destination) <= ArrivalDistance)
        {
            _routeIndex++;
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Blizzard, [.. route], shelterRadius, damage);
}
