using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class BitingColdAction : IBossAction
{
    private const float WarmRadius = 105f;
    private const float SecondsToFreeze = 15f;
    private const float FrozenSeconds = 1.8f;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        boss.Announce(Localize("O frio está congelando você! Esquente-se nas fogueiras!"));
        boss.Unleash(new BitingColdHazard(
            FindFires(boss), WarmRadius, SecondsToFreeze, boss.Traits.BlastDamage, FrozenSeconds));
        return true;
    }

    public static List<Vector2> FindFires(Boss boss)
    {
        return boss.Layout.CrystalCells.Select(ZoneLayout.ToPosition).ToList();
    }
}
