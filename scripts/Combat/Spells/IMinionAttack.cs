using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat.Spells;

public interface IMinionAttack
{
    float Reach { get; }

    bool CanReach(Vector2 origin, Enemy target);

    void Strike(Vector2 origin, Enemy target);
}
