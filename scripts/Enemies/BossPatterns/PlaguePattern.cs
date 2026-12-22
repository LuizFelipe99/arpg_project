using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class PlaguePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new PlagueCloudAction(1), new SporeAction(8f)],
            2 => [new PlagueCloudAction(1), new SporeAction(7f), new ContagionAction()],
            _ => [new PlagueCloudAction(1), new ContagionAction(), new SporeAction(6f)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new SporeAction(7f) : new PlagueStormAction();
    }

    public IBossAction? CreateTormentAttack(int phase) => new SporeBloomAction();
}
