using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat;

public readonly record struct ConeShape(Vector2 Origin, Vector2 Direction, float Range, float HalfAngle)
{
    private const float PointBlankDistance = 60f;

    public bool Contains(Enemy enemy)
    {
        var offset = enemy.Center - Origin;
        var sideDistance = Mathf.Abs(Direction.Cross(offset));
        var isInFront = Direction.Dot(offset) > 0f;
        return Mathf.Abs(Direction.AngleTo(offset)) <= HalfAngle
            || (isInFront && sideDistance <= enemy.HurtRadius)
            || offset.Length() <= PointBlankDistance;
    }
}
