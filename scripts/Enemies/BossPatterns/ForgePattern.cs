using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class ForgePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        if (phase < Boss.FinalPhase)
        {
            return [new ChargeAction(), new MeteorAction(phase), new OrbAction(phase)];
        }

        return [new MeteorAction(phase), new ChargeAction(), new OrbAction(phase), new CataclysmAction()];
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new MinionShieldAction() : new CataclysmAction();
    }
}
