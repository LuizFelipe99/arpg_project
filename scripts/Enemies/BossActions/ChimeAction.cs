using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ChimeAction : HazardSequenceAction
{
    private const int HourCount = 12;
    private const float DialRadiusRatio = 0.28f;
    private const float ImpactDelay = 1.1f;
    private const float SecondsBetweenHours = 0.32f;
    private const float FinalStrikeRadiusRatio = 1.7f;

    protected override IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target)
    {
        var traits = boss.Traits;
        var arena = boss.Layout.Bounds;
        var center = arena.GetCenter();
        var dialRadius = Mathf.Min(arena.Size.X, arena.Size.Y) * DialRadiusRatio;
        var firstHour = boss.Random.Next(HourCount);
        for (var hourIndex = 0; hourIndex < HourCount; hourIndex++)
        {
            var angle = Mathf.Tau * (firstHour + hourIndex) / HourCount - Mathf.Pi / 2f;
            var position = center + Vector2.FromAngle(angle) * dialRadius;
            if (!IsWalkable(boss, position))
            {
                continue;
            }

            yield return new HazardStep(
                hourIndex * SecondsBetweenHours,
                new BlastHazard(position, traits.TormentRadius, ImpactDelay, traits.TormentDamage));
        }

        yield return new HazardStep(
            HourCount * SecondsBetweenHours,
            new BlastHazard(center, traits.TormentRadius * FinalStrikeRadiusRatio, ImpactDelay, traits.TormentDamage));
    }
}
