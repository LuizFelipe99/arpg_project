using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class EclipsePattern : IBossPattern
{
    private const int FinalPhaseWaves = 3;

    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new ShadowSpiralAction(1), new ShadowEchoAction(1), new ShadowStepAction(3)],
            2 => [new EclipseAction(2), new ShadowEchoAction(1), new ShadowStepAction(4), new ShadowSpiralAction(1)],
            _ => [new EclipseAction(FinalPhaseWaves), new ShadowEchoAction(2), new ShadowStepAction(5), new ShadowSpiralAction(2)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase) => new EclipseAction(phase);
}
