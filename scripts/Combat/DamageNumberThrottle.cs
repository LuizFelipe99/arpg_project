using ArpgBase.Enemies;
using Godot;

namespace ArpgBase.Combat;

public sealed class DamageNumberThrottle
{
    private const ulong MinimumIntervalMilliseconds = 120;

    private readonly Dictionary<Enemy, ulong> _lastShownMillisecondsByEnemy = [];

    public bool ShouldShow(Enemy enemy, bool isCritical)
    {
        var now = Time.GetTicksMsec();
        if (!isCritical && _lastShownMillisecondsByEnemy.TryGetValue(enemy, out var lastShown)
            && now - lastShown < MinimumIntervalMilliseconds)
        {
            return false;
        }

        _lastShownMillisecondsByEnemy[enemy] = now;
        return true;
    }

    public void Forget(Enemy enemy)
    {
        _lastShownMillisecondsByEnemy.Remove(enemy);
    }

    public void Clear()
    {
        _lastShownMillisecondsByEnemy.Clear();
    }
}
