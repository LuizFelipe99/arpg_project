using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class WinterPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return
        [
            new GlacialGazeAction(),
            new SnuffFiresAction(phase),
            new IceLanceAction(phase),
            new WhiteoutAction()
        ];
    }

    public IBossAction CreateFightOpening() => new BitingColdAction();

    public IBossAction CreatePhaseOpening(int phase) => new SnuffFiresAction(phase);
}
