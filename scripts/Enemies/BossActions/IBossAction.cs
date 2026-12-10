using ArpgBase.Players;

namespace ArpgBase.Enemies.BossActions;

public interface IBossAction
{
    bool Advance(Boss boss, Player target, float elapsedSeconds);
}
