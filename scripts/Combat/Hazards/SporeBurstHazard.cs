using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class SporeBurstHazard(IReadOnlyList<Vector2> positions, float radius, float delay, float damage) : IHazard
{
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        foreach (var position in positions)
        {
            field.Effects.EmitBurst(position, PlagueCloudHazard.PlagueColor, 22, radius * 2.5f);
        }

        field.HitPlayers(damage, 0.4f, player => positions.Any(position => player.GlobalPosition.DistanceTo(position) <= radius));
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = Mathf.Clamp(_elapsedSeconds / delay, 0f, 1f);
        foreach (var position in positions)
        {
            field.DrawCircle(position, radius, new Color(PlagueCloudHazard.PlagueColor, 0.12f));
            field.DrawCircle(position, radius * progress, new Color(PlagueCloudHazard.PlagueColor, 0.3f));
            field.DrawArc(position, radius, 0f, Mathf.Tau, 48, new Color(PlagueCloudHazard.PlagueColor, 0.95f), 3f);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.SporeBurst, [.. positions], radius, delay, damage);
}
