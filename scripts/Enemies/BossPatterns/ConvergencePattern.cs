using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class ConvergencePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new SeismicLeapAction(1), new VoidPoolTrailAction(4), new StalactiteAction(4)],
            2 => [new PlagueCloudAction(1), new ClockHandsAction(0.4f, 1.1f, 7f), new SporeAction(7f), new VoidCloneAction(6f)],
            _ =>
            [
                new FloorCollapseAction(), new EchoVolleyAction(), new SeismicLeapAction(2),
                new SporeBloomAction(), new ChimeAction(), new CollapseAction(3, 1.8f)
            ]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new ShockwaveAction() : new CollapseAction(4, 1.7f);
    }
}
