using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ClockHandsAction(float hourSpeed, float minuteSpeed, float durationSeconds) : IBossAction
{
    private const float WarningSeconds = 1.3f;

    private float _elapsedSeconds;
    private bool _hasStarted;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasStarted)
        {
            _hasStarted = true;
            var startAngle = boss.GlobalPosition.AngleToPoint(target.GlobalPosition) + Mathf.Pi / 2f;
            var direction = boss.Random.Next(2) == 0 ? 1f : -1f;
            boss.Hazards.Add(new ClockHandsHazard(
                boss.GlobalPosition, startAngle, hourSpeed * direction, minuteSpeed * direction, durationSeconds, boss.Traits.HandDamage));
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= WarningSeconds + durationSeconds;
    }
}
