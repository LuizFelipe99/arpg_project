using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class EclipsePattern : IBossPattern
{
    private const int FinalPhaseWaves = 3;

    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new ShadowSpiralAction(1), new OrbAction(phase), new ChargeAction()],
            2 => [new ShadowSpiralAction(1), new EclipseAction(2), new OrbAction(phase)],
            _ => [new ShadowSpiralAction(2), new ChargeAction(), new EclipseAction(FinalPhaseWaves), new OrbAction(phase)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new MinionShieldAction() : new EclipseAction(FinalPhaseWaves);
    }
}
