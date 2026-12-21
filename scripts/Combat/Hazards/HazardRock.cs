using Godot;

namespace ArpgBase.Combat.Hazards;

public sealed class HazardRock(Vector2 position, float radius)
{
    public Vector2 Position { get; } = position;
    public float Radius { get; } = radius;

    public bool Shelters(Vector2 origin, Vector2 target)
    {
        var toTarget = target - origin;
        var targetDistance = toTarget.Length();
        if (targetDistance <= Mathf.Epsilon)
        {
            return false;
        }

        var direction = toTarget / targetDistance;
        var alongLine = (Position - origin).Dot(direction);
        if (alongLine <= 0f || alongLine >= targetDistance)
        {
            return false;
        }

        var closestPoint = origin + direction * alongLine;
        return closestPoint.DistanceTo(Position) <= Radius;
    }
}
