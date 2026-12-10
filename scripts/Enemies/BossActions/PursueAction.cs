using ArpgBase.Players;

namespace ArpgBase.Enemies.BossActions;

public sealed class PursueAction(int phase) : IBossAction
{
    private float _remainingSeconds = 2.4f - 0.45f * phase;

    public bool Advance(Boss boss, Player target, float elapsedSeconds)
    {
        boss.Chase(target, elapsedSeconds);
        _remainingSeconds -= elapsedSeconds;
        return _remainingSeconds <= 0f;
    }
}
