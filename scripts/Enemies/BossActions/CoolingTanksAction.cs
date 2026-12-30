using ArpgBase.Combat.Hazards;
using ArpgBase.World;

namespace ArpgBase.Enemies.BossActions;

public sealed class CoolingTanksAction : IBossAction
{
    private const float Reach = 86f;
    private const float RefillSeconds = 18f;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        var tanks = boss.Layout.CrystalCells.Select(ZoneLayout.ToPosition).ToList();
        boss.Unleash(new CoolingTanksHazard(tanks, Reach, RefillSeconds));
        boss.Announce(Localize("Ele esquenta sem parar! Atraia-o para um tanque de água!"));
        return true;
    }
}
