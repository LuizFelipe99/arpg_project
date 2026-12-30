using ArpgBase.Combat.Hazards;

namespace ArpgBase.Enemies.BossActions;

public sealed class WhiteoutAction : IBossAction
{
    private const float StormSeconds = 6.5f;
    private const float ExhaustionSeconds = 3f;

    private float _elapsedSeconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (_elapsedSeconds == 0f)
        {
            boss.Announce(Localize("NEVASCA! Fique perto de uma fogueira acesa!"));
            boss.Unleash(new WhiteoutHazard(StormSeconds));
        }

        _elapsedSeconds += elapsedSeconds;
        if (_elapsedSeconds < WhiteoutHazard.WarningSeconds + StormSeconds)
        {
            boss.Chase(target, elapsedSeconds);
            return false;
        }

        boss.Announce(Localize("A Rainha ficou sem forças! Ataque agora!"));
        boss.PlanAction(new StunnedAction(ExhaustionSeconds, true));
        return true;
    }
}
