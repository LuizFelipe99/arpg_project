using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class FurnaceRingAction(int blastCount) : IBossAction
{
    private const float SafeRadius = 125f;
    private const float OuterRadius = 470f;
    private const float FirstDelay = 2.1f;
    private const float NextDelay = 1.3f;
    private const float RecoverySeconds = 0.6f;

    private int _launchedBlasts;
    private float _waitSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (_launchedBlasts == blastCount)
        {
            return true;
        }

        Blaze(boss);
        return false;
    }

    private void Blaze(Boss boss)
    {
        var isOuterRing = _launchedBlasts % 2 == 0;
        var delay = _launchedBlasts == 0 ? FirstDelay : NextDelay;
        boss.Announce(isOuterRing ? Localize("Fornalha aberta! Cole nele!") : Localize("Agora se afaste!"));
        boss.Unleash(isOuterRing
            ? new FurnaceRingHazard(boss.GlobalPosition, SafeRadius, OuterRadius, delay, boss.Traits.SweepDamage)
            : new FurnaceRingHazard(boss.GlobalPosition, 0f, SafeRadius + 40f, delay, boss.Traits.SweepDamage));
        _launchedBlasts++;
        _waitSeconds = _launchedBlasts == blastCount ? delay + RecoverySeconds : delay;
    }
}
