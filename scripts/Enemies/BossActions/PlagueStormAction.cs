namespace ArpgBase.Enemies.BossActions;

public sealed class PlagueStormAction : IBossAction
{
    private readonly PlagueCloudAction _clouds = new(2);
    private readonly ContagionAction _contagion = new();
    private bool _hasAnnounced;
    private bool _haveCloudsFinished;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasAnnounced)
        {
            _hasAnnounced = true;
            boss.Announce(Localize("PESTE! Duas nuvens e contágio ao mesmo tempo!"));
        }

        _haveCloudsFinished = _haveCloudsFinished || _clouds.Advance(boss, target, elapsedSeconds);
        return _contagion.Advance(boss, target, elapsedSeconds) && _haveCloudsFinished;
    }
}
