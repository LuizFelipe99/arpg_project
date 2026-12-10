using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class WinterPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        IReadOnlyList<IBossAction> attacks = [new IceLanceAction(phase), new OrbAction(phase), new GlacialGazeAction()];
        return phase < Boss.FinalPhase ? attacks : [.. attacks, new BlizzardAction()];
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new BlizzardAction() : new MinionShieldAction();
    }
}
