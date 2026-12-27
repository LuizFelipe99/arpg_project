using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class ContagionAction : IBossAction
{
    private const float MarkSeconds = 5f;
    private const float PuddleRadius = 42f;
    private const float PuddleSeconds = 6f;
    private const float ActionSeconds = 0.6f;

    private float _elapsedSeconds;
    private bool _hasInfected;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasInfected)
        {
            _hasInfected = true;
            boss.Hazards.Add(new ContagionHazard(MarkSeconds, PuddleRadius, PuddleSeconds, boss.Traits.ContagionDamage));
            boss.Announce(Localize("Contágio! Você deixa veneno por onde passa: não volte pelo mesmo caminho."));
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }
}
