using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class TidePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        if (phase == 1)
        {
            return [new TentacleSlamAction(phase), new OrbAction(phase), new TidalWaveAction(phase)];
        }

        return [new OrbAction(phase), new WhirlpoolAction(), new TentacleSlamAction(phase), new TidalWaveAction(phase)];
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new MinionShieldAction() : new TidalWaveAction(phase + 1);
    }
}
