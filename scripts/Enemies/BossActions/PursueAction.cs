
namespace ArpgBase.Enemies.BossActions;

public sealed class PursueAction(float seconds) : IBossAction
{
    private float _remainingSeconds = seconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        boss.Chase(target, elapsedSeconds);
        _remainingSeconds -= elapsedSeconds;
        return _remainingSeconds <= 0f;
    }
}
