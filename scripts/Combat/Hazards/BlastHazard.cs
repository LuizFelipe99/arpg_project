using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class BlastHazard(Vector2 position, float radius, float delay, float damage) : IHazard
{
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        field.Effects.ShowExplosion(position, radius, ElementPalette.FromColor(HazardField.WarningColor), true);
        field.Effects.EmitBurst(position, HazardField.WarningColor.Lightened(0.4f), 18, radius * 4f);
        field.HitPlayers(damage, 0f, player => player.GlobalPosition.DistanceTo(position) <= radius);
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = _elapsedSeconds / delay;
        field.DrawCircle(position, radius, new Color(HazardField.WarningColor, 0.16f));
        field.DrawCircle(position, radius * progress, new Color(HazardField.WarningColor, 0.3f));
        field.DrawArc(position, radius, 0f, Mathf.Tau, 40, new Color(HazardField.WarningColor, 0.95f), 3f);
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Blast, [position], radius, delay, damage);
}
