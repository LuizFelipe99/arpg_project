
namespace ArpgBase.Enemies.BossActions;

public interface IBossAction
{
    bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds);
}
