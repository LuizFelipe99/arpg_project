namespace ArpgBase.Enemies.BossActions;

public sealed class FinalHourAction : IBossAction
{
    private readonly RewindAction _rewind = new();
    private readonly ClockHandsAction _hands = new(0.55f, 1.5f, 7f);
    private bool _hasAnnounced;
    private bool _hasRewindFinished;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasAnnounced)
        {
            _hasAnnounced = true;
            boss.Announce(Localize("HORA FINAL! Ponteiros e Rebobinar ao mesmo tempo!"));
        }

        _hasRewindFinished = _hasRewindFinished || _rewind.Advance(boss, target, elapsedSeconds);
        return _hands.Advance(boss, target, elapsedSeconds) && _hasRewindFinished;
    }
}
