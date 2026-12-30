using ArpgBase.World;
using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class FireBreathHazard(
    Vector2 origin, float startAngle, float sweepAngle, float reach, float sweepSeconds, float tickDamage) : IHazard
{
    public const float WarningSeconds = 0.9f;

    private const float HalfWidth = 0.27f;
    private const float TickSeconds = 0.3f;
    private const float RayStep = 20f;
    private const int RayCount = 12;

    private float _elapsedSeconds;
    private float _secondsUntilTick;

    private float SweepProgress => Mathf.Clamp((_elapsedSeconds - WarningSeconds) / sweepSeconds, 0f, 1f);
    private float CurrentAngle => startAngle + sweepAngle * SweepProgress;

    public bool Advance(HazardField field, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < WarningSeconds)
        {
            return false;
        }

        _secondsUntilTick -= elapsedSeconds;
        if (_secondsUntilTick <= 0f)
        {
            _secondsUntilTick = TickSeconds;
            field.HitPlayers(tickDamage, 0f, player => IsInFlames(field.Layout, player.GlobalPosition));
        }

        return _elapsedSeconds >= WarningSeconds + sweepSeconds;
    }

    public void Draw(HazardField field)
    {
        if (_elapsedSeconds < WarningSeconds)
        {
            var warningStart = Mathf.Min(startAngle, startAngle + sweepAngle) - HalfWidth;
            var warningWidth = Mathf.Abs(sweepAngle) + HalfWidth * 2f;
            DrawFan(field, warningStart, warningWidth, 1f, new Color(HazardField.WarningColor, 0.14f));
            DrawFan(field, startAngle - HalfWidth, HalfWidth * 2f, _elapsedSeconds / WarningSeconds, new Color(HazardField.WarningColor, 0.35f));
            return;
        }

        DrawFan(field, CurrentAngle - HalfWidth, HalfWidth * 2f, 1f, new Color(BurningGroundHazard.FlameColor, 0.45f));
        DrawFan(field, CurrentAngle - HalfWidth * 0.6f, HalfWidth * 1.2f, 0.85f, new Color(BurningGroundHazard.FlameColor.Lightened(0.35f), 0.5f));
        DrawFan(field, CurrentAngle - HalfWidth * 0.28f, HalfWidth * 0.56f, 0.6f, new Color(1f, 0.92f, 0.62f, 0.55f));
    }

    public HazardMessage Describe() =>
        HazardMessage.Of(HazardKind.FireBreath, [origin], startAngle, sweepAngle, reach, sweepSeconds, tickDamage);

    private bool IsInFlames(ZoneLayout layout, Vector2 position)
    {
        var isWithinReach = origin.DistanceTo(position) <= reach;
        var isInArc = Mathf.Abs(Mathf.AngleDifference(CurrentAngle, origin.AngleToPoint(position))) <= HalfWidth;
        return isWithinReach && isInArc && layout.HasClearPath(origin, position, 0f);
    }

    private void DrawFan(HazardField field, float firstAngle, float width, float reachShare, Color color)
    {
        var outline = new List<Vector2> { origin };
        for (var rayIndex = 0; rayIndex <= RayCount; rayIndex++)
        {
            var angle = firstAngle + width * rayIndex / RayCount;
            outline.Add(FindRayEnd(field.Layout, angle, reach * reachShare));
        }

        for (var pointIndex = 1; pointIndex < outline.Count - 1; pointIndex++)
        {
            Vector2[] slice = [origin, outline[pointIndex], outline[pointIndex + 1]];
            field.DrawPrimitive(slice, [color, color, color], []);
        }
    }

    private Vector2 FindRayEnd(ZoneLayout layout, float angle, float length)
    {
        var direction = Vector2.FromAngle(angle);
        var distance = RayStep;
        while (distance < length && layout.IsWalkable(ZoneLayout.ToCell(origin + direction * distance)))
        {
            distance += RayStep;
        }

        return origin + direction * Mathf.Min(distance, length);
    }
}
