using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class OrbHazard(Vector2 origin, Vector2 velocity, float damage, float slow, Color color) : IHazard
{
    private const float OrbRadius = 11f;
    private const float PlayerRadius = 14f;

    private readonly ElementPalette _palette = HazardPaint.CreatePalette(color);

    private Vector2 _position = origin;
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        _position += velocity * elapsedSeconds;
        var hasHitPlayer = field.HitPlayersWithin(_position, OrbRadius + PlayerRadius, damage, slow);
        return hasHitPlayer || !field.Layout.IsWalkable(ZoneLayout.ToCell(_position));
    }

    public void Draw(HazardField field)
    {
        HazardPaint.DrawOrb(field, _position, OrbRadius, velocity, _elapsedSeconds, _palette);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Orb, [_position, velocity], damage, slow) with { Tint = color };
}
