using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public interface IBossPattern
{
    IReadOnlyList<IBossAction> CreateAttacks(int phase);

    IBossAction CreatePhaseOpening(int phase);

    IBossAction? CreateFightOpening() => null;

    float FindPursuitSeconds(int phase) => 2.4f - 0.45f * phase;

    float? FindSecondsToOverheat(int phase) => null;

    IBossAction? CreateTormentAttack(int phase) => null;
}
