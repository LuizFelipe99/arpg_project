using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public sealed class ClockworkPattern : IBossPattern
{
    public IReadOnlyList<IBossAction> CreateAttacks(int phase)
    {
        return phase switch
        {
            1 => [new RewindAction(), new ClockHandsAction(0.35f, 0.9f, 6f)],
            2 => [new RewindAction(), new ClockHandsAction(0.4f, 1.1f, 7f), new HourglassAction(4, 1f, 1.8f)],
            _ => [new RewindAction(), new ClockHandsAction(0.5f, 1.4f, 7f), new HourglassAction(6, 0.8f, 1.6f)]
        };
    }

    public IBossAction CreatePhaseOpening(int phase)
    {
        return phase < Boss.FinalPhase ? new HourglassAction(4, 1f, 1.8f) : new FinalHourAction();
    }

    public IBossAction? CreateTormentAttack(int phase) => new ChimeAction();
}
