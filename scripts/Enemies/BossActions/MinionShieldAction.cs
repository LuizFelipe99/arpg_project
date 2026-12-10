using ArpgBase.Players;

namespace ArpgBase.Enemies.BossActions;

public sealed class MinionShieldAction : IBossAction
{
    private const float ReturnSpeed = 420f;
    private const float ArrivalDistance = 16f;
    private const float MaximumReturnSeconds = 3f;
    private const float RingInterval = 1.9f;
    private const int RingOrbCount = 14;
    private const float ExhaustionSeconds = 4f;

    private List<Enemy>? _minions;
    private float _returnSeconds;
    private float _timeUntilRing = RingInterval;
    private int _launchedRings;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        boss.IsShielded = true;
        if (_minions is null)
        {
            ReturnToCenter(boss, elapsedSeconds);
            return false;
        }

        if (_minions.TrueForAll(minion => !minion.IsAlive))
        {
            boss.IsShielded = false;
            boss.Announce("O escudo caiu! Ataque agora!");
            boss.PlanAction(new StunnedAction(ExhaustionSeconds, true));
            return true;
        }

        _timeUntilRing -= elapsedSeconds;
        if (_timeUntilRing > 0f)
        {
            return false;
        }

        _timeUntilRing = RingInterval;
        OrbAction.LaunchRing(boss, RingOrbCount, _launchedRings * 0.5f);
        _launchedRings++;
        return false;
    }

    private void ReturnToCenter(Boss boss, float elapsedSeconds)
    {
        var center = boss.Layout.Bounds.GetCenter();
        _returnSeconds += elapsedSeconds;
        if (boss.GlobalPosition.DistanceTo(center) > ArrivalDistance && _returnSeconds < MaximumReturnSeconds)
        {
            boss.Move(boss.GlobalPosition.DirectionTo(center) * ReturnSpeed);
            return;
        }

        _minions = boss.SummonMinions();
        boss.Announce(boss.Traits.ShieldMessage);
    }
}
