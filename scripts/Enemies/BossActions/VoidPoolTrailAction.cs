using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class VoidPoolTrailAction(int poolCount) : IBossAction
{
    private const float PoolIntervalSeconds = 0.55f;
    private const float WarningSeconds = 0.9f;
    private const float LifetimeSeconds = 22f;

    private int _remainingPools = poolCount;
    private float _secondsUntilPool;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _secondsUntilPool -= elapsedSeconds;
        if (_secondsUntilPool > 0f)
        {
            return false;
        }

        if (_remainingPools == 0)
        {
            return true;
        }

        _remainingPools--;
        _secondsUntilPool = PoolIntervalSeconds;
        var traits = boss.Traits;
        boss.Hazards.Add(new VoidPoolHazard(target.GlobalPosition, traits.PoolRadius, WarningSeconds, LifetimeSeconds, traits.PoolDamage));
        return false;
    }
}
