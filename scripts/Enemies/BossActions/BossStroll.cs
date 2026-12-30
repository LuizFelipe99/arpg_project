using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class BossStroll
{
    private const float Speed = 420f;
    private const float ArrivalDistance = 16f;
    private const float MaximumSeconds = 3f;

    private float _elapsedSeconds;

    public bool Reach(Boss boss, Vector2 destination, float elapsedSeconds)
    {
        _elapsedSeconds += elapsedSeconds;
        if (boss.GlobalPosition.DistanceTo(destination) <= ArrivalDistance || _elapsedSeconds >= MaximumSeconds)
        {
            return true;
        }

        boss.Move(boss.GlobalPosition.DirectionTo(destination) * Speed);
        return false;
    }
}
