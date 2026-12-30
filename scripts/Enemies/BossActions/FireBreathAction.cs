using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class FireBreathAction(int sweepCount) : IBossAction
{
    private const float SweepAngle = 2.7f;
    private const float SweepSeconds = 2.1f;
    private const float Reach = 520f;
    private const float RecoverySeconds = 0.5f;
    private const float DamageShare = 0.6f;

    private int _launchedSweeps;
    private float _waitSeconds;
    private float _turnDirection = 1f;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _waitSeconds -= elapsedSeconds;
        if (_waitSeconds > 0f)
        {
            return false;
        }

        if (_launchedSweeps == sweepCount)
        {
            return true;
        }

        if (_launchedSweeps == 0)
        {
            _turnDirection = boss.Random.Next(2) == 0 ? 1f : -1f;
            boss.Announce(Localize("Baforada! Corra ou se esconda atrás de um pilar!"));
        }

        Breathe(boss, target);
        return false;
    }

    private void Breathe(Boss boss, IEnemyTarget target)
    {
        var sweep = SweepAngle * _turnDirection;
        var startAngle = boss.GlobalPosition.AngleToPoint(target.GlobalPosition) - sweep / 2f;
        boss.Unleash(new FireBreathHazard(
            boss.GlobalPosition, startAngle, sweep, Reach, SweepSeconds, boss.Traits.BlastDamage * DamageShare));
        _turnDirection = -_turnDirection;
        _launchedSweeps++;
        _waitSeconds = FireBreathHazard.WarningSeconds + SweepSeconds + RecoverySeconds;
    }
}
