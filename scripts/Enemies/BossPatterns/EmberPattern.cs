using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class EmberPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        IReadOnlyList<IBossAction> attacks = [new MeteorAction(phase), new ChargeAction(), new OrbAction(phase)];
        return phase < Boss.FinalPhase ? attacks : [.. attacks, new CataclysmAction()];
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new MinionShieldAction() : new CataclysmAction();
    }
}
