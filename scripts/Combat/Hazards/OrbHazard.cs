using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class OrbHazard(Vector2 origin, Vector2 velocity, float damage, float slow, Color color) : IHazard
{
    private const float OrbRadius = 11f;
    private const float PlayerRadius = 14f;

    private Vector2 _position = origin;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _position += velocity * elapsedSeconds;
        var hasHitPlayer = field.HitPlayers(damage, slow, player =>
            player.GlobalPosition.DistanceTo(_position) <= OrbRadius + PlayerRadius);
        return hasHitPlayer || !field.Layout.IsWalkable(ZoneLayout.ToCell(_position));
    }

    public void Draw(HazardField field)
    {
        field.DrawCircle(_position, OrbRadius * 1.9f, new Color(color, 0.25f));
        field.DrawCircle(_position, OrbRadius + 2f, color.Darkened(0.65f));
        field.DrawCircle(_position, OrbRadius, color);
        field.DrawCircle(_position, OrbRadius * 0.5f, color.Lightened(0.7f));
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Orb, [_position, velocity], damage, slow) with { Tint = color };
}
