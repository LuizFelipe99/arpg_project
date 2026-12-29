using ArpgBase.Combat;
using Godot;

namespace ArpgBase.Enemies;

public interface IEnemyTarget
{
    Vector2 GlobalPosition { get; }
    bool CanBeTargeted { get; }
    void TakeDamage(float amount, Element element, float slow = 0f);
}
