using Godot;

namespace ArpgBase.Enemies;

public sealed class EnemyNetworkIndex
{
    private readonly Dictionary<int, Enemy> _enemiesByNetworkId = [];
    private ulong _builtPhysicsFrame = ulong.MaxValue;

    public Enemy? Find(IReadOnlyList<Enemy> enemies, int networkId)
    {
        RefreshOncePerFrame(enemies);
        return _enemiesByNetworkId.TryGetValue(networkId, out var enemy) && IsCurrent(enemy, networkId)
            ? enemy
            : enemies.FirstOrDefault(candidate => candidate.NetworkId == networkId);
    }

    private static bool IsCurrent(Enemy enemy, int networkId)
    {
        return GodotObject.IsInstanceValid(enemy) && enemy.IsAlive && enemy.IsInsideTree() && enemy.NetworkId == networkId;
    }

    private void RefreshOncePerFrame(IReadOnlyList<Enemy> enemies)
    {
        var physicsFrame = Engine.GetPhysicsFrames();
        if (physicsFrame == _builtPhysicsFrame)
        {
            return;
        }

        _builtPhysicsFrame = physicsFrame;
        _enemiesByNetworkId.Clear();
        foreach (var enemy in enemies)
        {
            _enemiesByNetworkId[enemy.NetworkId] = enemy;
        }
    }
}
