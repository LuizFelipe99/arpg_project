using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class CataclysmHazard(
    IReadOnlyList<Vector2> safePositions,
    float safeRadius,
    float delay,
    float damage) : IHazard
{
    private float _elapsedSeconds;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < delay)
        {
            return false;
        }

        var bounds = field.Layout.Bounds;
        field.Effects.ShowExplosion(
            bounds.GetCenter(), bounds.Size.X / 2f, ElementPalette.FromColor(HazardField.WarningColor), true);
        field.HitPlayers(damage, 0f, player => safePositions.All(safePosition =>
            player.GlobalPosition.DistanceTo(safePosition) > safeRadius));
        return true;
    }

    public void Draw(HazardField field)
    {
        var progress = _elapsedSeconds / delay;
        field.DrawRect(field.Layout.Bounds, new Color(HazardField.WarningColor, 0.1f + 0.28f * progress));
        foreach (var safePosition in safePositions)
        {
            field.DrawCircle(safePosition, safeRadius, new Color(HazardField.SafeColor, 0.4f));
            field.DrawArc(safePosition, safeRadius, 0f, Mathf.Tau, 48, HazardField.SafeColor, 5f);
        }
    }

    public HazardMessage Describe() => HazardMessage.Of(HazardKind.Cataclysm, [.. safePositions], safeRadius, delay, damage);
}
