
namespace ArpgBase.Enemies.BossActions;

public sealed class StunnedAction(float seconds, bool isVulnerable) : IBossAction
{
    private float _remainingSeconds = seconds;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        _remainingSeconds -= elapsedSeconds;
        boss.IsVulnerable = isVulnerable && _remainingSeconds > 0f;
        return _remainingSeconds <= 0f;
    }
}
