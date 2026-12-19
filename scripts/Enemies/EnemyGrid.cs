using Godot;

namespace ArpgBase.Enemies;

public sealed class EnemyGrid(float cellSize)
{
    private readonly Dictionary<Vector2I, List<Enemy>> _enemiesByCell = [];
    private readonly Stack<List<Enemy>> _spareLists = new();
    private ulong _builtPhysicsFrame = ulong.MaxValue;
    private float _maximumHurtRadius;
    private bool _isDirty = true;

    public void MarkDirty()
    {
        _isDirty = true;
    }

    public void FindWithin(IReadOnlyList<Enemy> enemies, Vector2 position, float radius, List<Enemy> results)
    {
        RefreshIfNeeded(enemies);
        var reach = radius + _maximumHurtRadius;
        var firstCell = ToCell(position - Vector2.One * reach);
        var lastCell = ToCell(position + Vector2.One * reach);
        for (var column = firstCell.X; column <= lastCell.X; column++)
        {
            for (var row = firstCell.Y; row <= lastCell.Y; row++)
            {
                if (!_enemiesByCell.TryGetValue(new Vector2I(column, row), out var cellEnemies))
                {
                    continue;
                }

                foreach (var enemy in cellEnemies)
                {
                    if (enemy.IsAlive && enemy.Center.DistanceTo(position) <= radius + enemy.HurtRadius)
                    {
                        results.Add(enemy);
                    }
                }
            }
        }
    }

    private void RefreshIfNeeded(IReadOnlyList<Enemy> enemies)
    {
        var physicsFrame = Engine.GetPhysicsFrames();
        if (!_isDirty && physicsFrame == _builtPhysicsFrame)
        {
            return;
        }

        Rebuild(enemies);
        _builtPhysicsFrame = physicsFrame;
        _isDirty = false;
    }

    private void Rebuild(IReadOnlyList<Enemy> enemies)
    {
        foreach (var cellEnemies in _enemiesByCell.Values)
        {
            cellEnemies.Clear();
            _spareLists.Push(cellEnemies);
        }

        _enemiesByCell.Clear();
        _maximumHurtRadius = 0f;
        foreach (var enemy in enemies)
        {
            _maximumHurtRadius = Mathf.Max(_maximumHurtRadius, enemy.HurtRadius);
            var cell = ToCell(enemy.Center);
            if (!_enemiesByCell.TryGetValue(cell, out var cellEnemies))
            {
                cellEnemies = _spareLists.Count > 0 ? _spareLists.Pop() : [];
                _enemiesByCell[cell] = cellEnemies;
            }

            cellEnemies.Add(enemy);
        }
    }

    private Vector2I ToCell(Vector2 position)
    {
        return (Vector2I)(position / cellSize).Floor();
    }
}
