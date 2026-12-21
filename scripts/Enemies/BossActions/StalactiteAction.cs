using ArpgBase.Combat.Hazards;
using ArpgBase.World;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class StalactiteAction(int stoneCount) : IBossAction
{
    public const float ImpactDelay = 1.6f;

    private const float RockRadius = 34f;
    private const float NearTargetDistance = 130f;
    private const float MinimumSpacing = 120f;
    private const float BossClearance = 150f;
    private const float ActionSeconds = 0.9f;
    private const int NearTargetStones = 2;
    private const int PlacementAttempts = 80;
    private const int NearTargetAttempts = 20;

    private float _elapsedSeconds;
    private bool _hasDropped;

    public bool Advance(Boss boss, IEnemyTarget target, float elapsedSeconds)
    {
        if (!_hasDropped)
        {
            Drop(boss, target);
        }

        _elapsedSeconds += elapsedSeconds;
        return _elapsedSeconds >= ActionSeconds;
    }

    private void Drop(Boss boss, IEnemyTarget target)
    {
        _hasDropped = true;
        var traits = boss.Traits;
        foreach (var position in PickPositions(boss, target.GlobalPosition))
        {
            boss.Hazards.Add(new StalactiteHazard(position, traits.BlastRadius, ImpactDelay, traits.BlastDamage, RockRadius));
        }
    }

    private List<Vector2> PickPositions(Boss boss, Vector2 targetPosition)
    {
        var positions = new List<Vector2>();
        for (var attempt = 0; attempt < PlacementAttempts && positions.Count < stoneCount; attempt++)
        {
            var prefersTarget = positions.Count < NearTargetStones && attempt < NearTargetAttempts;
            var candidate = prefersTarget
                ? targetPosition + Vector2.FromAngle(boss.Random.NextSingle() * Mathf.Tau) * NearTargetDistance * boss.Random.NextSingle()
                : PickAnywhere(boss);
            if (IsGoodSpot(boss, candidate, positions))
            {
                positions.Add(candidate);
            }
        }

        return positions;
    }

    private static Vector2 PickAnywhere(Boss boss)
    {
        var bounds = boss.Layout.Bounds.Grow(-ZoneLayout.CellSize * 3f);
        return bounds.Position + new Vector2(boss.Random.NextSingle() * bounds.Size.X, boss.Random.NextSingle() * bounds.Size.Y);
    }

    private static bool IsGoodSpot(Boss boss, Vector2 candidate, List<Vector2> chosen)
    {
        return boss.Layout.IsWalkable(ZoneLayout.ToCell(candidate))
            && candidate.DistanceTo(boss.GlobalPosition) > BossClearance
            && chosen.All(position => position.DistanceTo(candidate) >= MinimumSpacing)
            && boss.Hazards.Rocks.All(rock => rock.Position.DistanceTo(candidate) >= MinimumSpacing);
    }
}
