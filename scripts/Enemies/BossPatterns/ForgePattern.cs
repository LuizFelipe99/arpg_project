using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class ForgePattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new HammerCrackAction(3, 1), new ForgeChainAction()],
            2 => [new HammerCrackAction(2, 2), new ForgeChainAction(), new FurnaceRingAction(1)],
            _ => [new HammerCrackAction(3, 3), new FurnaceRingAction(3), new ForgeChainAction()]
        };
    }

    public IBossAction CreateFightOpening() => new CoolingTanksAction();

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new FurnaceRingAction(1) : new HammerCrackAction(4, 3);
    }

    public float FindPursuitSeconds(int phase) => 3.4f - 0.4f * phase;

    public float? FindSecondsToOverheat(int phase) => 26f - 4f * phase;
}
