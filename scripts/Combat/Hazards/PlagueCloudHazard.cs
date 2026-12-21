using ArpgBase.Players;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class PlagueCloudHazard(Vector2 start, float radius, float speed, float lifetimeSeconds, float tickDamage) : IHazard
{
    private const float TickSeconds = 0.4f;
    private const float FormSeconds = 1f;
    private const int PuffCount = 7;

    public static readonly Color PlagueColor = new(0.55f, 0.85f, 0.3f);
    private static readonly Color PlagueDarkColor = new(0.22f, 0.36f, 0.12f);

    private readonly Vector2 _start = start;
    private Vector2 _position = start;
    private float _elapsedSeconds;
    private float _secondsUntilTick;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < FormSeconds)
        {
            return false;
        }

        if (FindNearestPlayer(field) is { } player)
        {
            _position = _position.MoveToward(player.GlobalPosition, speed * elapsedSeconds);
        }

        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick <= 0f)
        {
            _secondsUntilTick = TickSeconds;
            field.HitPlayers(tickDamage, 0f, target => target.GlobalPosition.DistanceTo(_position) <= radius);
        }

        return _elapsedSeconds >= FormSeconds + lifetimeSeconds;
    }

    private Player? FindNearestPlayer(HazardField field)
    {
        return field.FindLivingPlayers().MinBy(player => player.GlobalPosition.DistanceSquaredTo(_position));
    }

    public void Draw(HazardField field)
    {
        var growth = Mathf.Clamp(_elapsedSeconds / FormSeconds, 0.2f, 1f);
        var remaining = FormSeconds + lifetimeSeconds - _elapsedSeconds;
        var fade = Mathf.Clamp(remaining, 0f, 1f);
        field.DrawCircle(_position, radius * growth, new Color(PlagueDarkColor, 0.35f * fade));
        for (var puffIndex = 0; puffIndex < PuffCount; puffIndex++)
        {
            var angle = _elapsedSeconds * 0.8f + puffIndex * Mathf.Tau / PuffCount;
            var offset = Vector2.FromAngle(angle) * radius * 0.45f * growth;
            field.DrawCircle(_position + offset, radius * 0.42f * growth, new Color(PlagueColor, 0.28f * fade));
        }

        field.DrawArc(_position, radius * growth, 0f, Mathf.Tau, 36, new Color(PlagueColor, 0.75f * fade), 2.5f);
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.PlagueCloud, [_start], radius, speed, lifetimeSeconds, tickDamage);
}
