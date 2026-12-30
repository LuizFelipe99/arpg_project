using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class TidePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new DiveAction(1), new TentacleGrabAction(4), new TidalWaveAction(phase)],
            2 => [new RisingTideAction(1), new TentacleGrabAction(5), new DiveAction(2), new WhirlpoolAction()],
            _ => [new RisingTideAction(2), new TentacleGrabAction(7), new DiveAction(3), new TidalWaveAction(phase)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new RisingTideAction(1) : new DiveAction(3);
    }
}
