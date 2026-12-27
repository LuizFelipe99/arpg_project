using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class HourglassAction(int stepCount, float warningSeconds, float activeSeconds) : IBossAction
{
    private const float ActionSeconds = 1f;

    private float _elapsedSeconds;
    private bool _hasStarted;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasStarted)
        {
            _hasStarted = true;
            boss.Hazards.Add(new HourglassHazard(
                boss.Layout.Bounds.GetCenter(), stepCount, warningSeconds, activeSeconds, boss.Traits.SandDamage));
            boss.Announce(Localize("Ampulheta! A areia troca de lado: fique nos quadrantes limpos."));
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }
}
