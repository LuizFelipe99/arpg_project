using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class VoidPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new VoidPoolTrailAction(4), new VoidCloneAction(6f)],
            2 => [new VoidPoolTrailAction(5), new VoidCloneAction(6f), new CollapseAction(3, 2f)],
            _ => [new VoidPoolTrailAction(6), new VoidCloneAction(5f), new CollapseAction(4, 1.7f)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new CollapseAction(3, 2f) : new CollapseAction(4, 1.7f);
    }

    public IBossAction? CreateTormentAttack(int phase) => new EchoVolleyAction();
}
