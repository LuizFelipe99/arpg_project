using ArpgBase.Enemies.BossActions;

namespace ArpgBase.Enemies.BossPatterns;

public interface IBossPattern
{
    IReadOnlyList<IBossAction> CreateAttacks(int phase);

    IBossAction CreatePhaseOpening(int phase);

    IBossAction? CreateTormentAttack(int phase) => null;
}
