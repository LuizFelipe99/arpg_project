using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class EmberPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new ChargeAction(), new FireBreathAction(1), new EmberFeastAction(3)],
            2 => [new ChargeAction(1, true), new FireBreathAction(1), new ChargeAction(1, true), new EmberFeastAction(4)],
            _ => [new ChargeAction(2, true), new FireBreathAction(2), new EmberFeastAction(5)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new EmberFeastAction(4) : new ChargeAction(3, true);
    }
}
