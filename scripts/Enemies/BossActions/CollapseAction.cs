using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class CollapseAction(int stepCount, float stepSeconds) : IBossAction
{
    private const float SafeRadius = 150f;
    private const float MinimumStepDistance = 280f;
    private const float MaximumStepDistance = 420f;
    private const int PlacementAttempts = 40;

    private float _elapsedSeconds;
    private bool _hasStarted;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasStarted)
        {
            Start(boss, target);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= stepCount * stepSeconds + 0.5f;
    }

    private void Start(Boss boss, IEnemyTarget target)
    {
        _hasStarted = true;
        var centers = new List<Vector2> { ClampInside(boss, target.GlobalPosition) };
        while (centers.Count < stepCount)
        {
            centers.Add(PickNextCenter(boss, centers[^1]));
        }

        boss.Hazards.Add(new CollapseHazard(centers, SafeRadius, stepSeconds, boss.Traits.CollapseDamage));
        boss.Announce(Localize("COLAPSO! Fique dentro do círculo azul e siga o próximo!"));
    }

    private static Vector2 PickNextCenter(Boss boss, Vector2 previous)
    {
        for (var attempt = 0; attempt < PlacementAttempts; attempt++)
        {
            var direction = Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Tau);
            var distance = Mathf.Lerp(MinimumStepDistance, MaximumStepDistance, boss.Random.NextSingle());
            var candidate = previous + direction * distance;
            if (IsInside(boss, candidate))
            {
                return candidate;
            }
        }

        return boss.Layout.Bounds.GetCenter();
    }

    private static Vector2 ClampInside(Boss boss, Vector2 position)
    {
        return IsInside(boss, position) ? position : boss.Layout.Bounds.GetCenter();
    }

    private static bool IsInside(Boss boss, Vector2 position)
    {
        var playableArea = boss.Layout.Bounds.Grow(-ZoneLayout.CellSize * 4f);
        return playableArea.HasPoint(position) && boss.Layout.IsWalkable(ZoneLayout.ToCell(position));
    }
}
