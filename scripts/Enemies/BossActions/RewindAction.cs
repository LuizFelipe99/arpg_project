using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class RewindAction : IBossAction
{
    private const float RewindSeconds = 4f;
    private const float BlastDelay = 0.9f;
    private const float BlastRadius = 110f;
    private const float ActionSeconds = 1f;

    private float _elapsedSeconds;
    private bool _hasMarked;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasMarked)
        {
            _hasMarked = true;
            boss.Hazards.Add(new RewindHazard(RewindSeconds, BlastDelay, BlastRadius, boss.Traits.RewindDamage));
            boss.Announce(Localize("Rebobinar! Em 4 s você volta para o relógio, e ele explode. Prepare o dash!"));
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }
}
