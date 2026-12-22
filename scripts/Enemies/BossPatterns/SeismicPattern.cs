using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class SeismicPattern : IBossPattern
{
    private const int FuryLeapCount = 3;

    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new SeismicLeapAction(1), new StalactiteAction(4)],
            2 => [new SeismicLeapAction(1), new StalactiteAction(6), new ShockwaveAction()],
            _ => [new SeismicLeapAction(FuryLeapCount), new ShockwaveAction(), new StalactiteAction(6)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new ShockwaveAction() : new FuryOpeningAction();
    }

    public IBossAction? CreateTormentAttack(int phase) => new FloorCollapseAction();
}
