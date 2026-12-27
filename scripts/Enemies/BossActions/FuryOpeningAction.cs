namespace ArpgBase.Enemies.BossActions;

public sealed class FuryOpeningAction : IBossAction
{
    private const int FuryLeapCount = 3;

    private readonly SeismicLeapAction _leaps = new(FuryLeapCount);
    private bool _hasAnnounced;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasAnnounced)
        {
            _hasAnnounced = true;
            boss.Announce(Localize("FÚRIA! Três saltos seguidos!"));
        }

        return _leaps.Advance(boss, target, elapsedSeconds);
    }
}
