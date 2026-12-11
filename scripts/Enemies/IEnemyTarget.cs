using Godot;

namespace ArpgBase.Enemies;

public interface IEnemyTarget
{
    Vector2 GlobalPosition { get; }
    bool CanBeTargeted { get; }
    void TakeDamage(float amount, float slow = 0f);
}
