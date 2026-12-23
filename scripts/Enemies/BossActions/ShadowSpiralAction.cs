using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class ShadowSpiralAction(int spiralCount) : HazardSequenceAction
{
    private const int ArmCount = 4;
    private const int StepsPerArm = 10;
    private const float ImpactDelay = 1f;
    private const float SecondsBetweenSteps = 0.16f;
    private const float SecondsBetweenSpirals = 1.7f;
    private const float FirstStepDistance = 80f;
    private const float DistancePerStep = 78f;
    private const float RadiansPerStep = 0.34f;

    protected override IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target)
    {
        var startAngle = boss.GlobalPosition.AngleToPoint(target.GlobalPosition);
        for (var spiralIndex = 0; spiralIndex < spiralCount; spiralIndex++)
        {
            var turnDirection = spiralIndex % 2 == 0 ? 1f : -1f;
            foreach (var step in PlanSpiral(boss, startAngle, turnDirection))
            {
                yield return step with { Seconds = step.Seconds + spiralIndex * SecondsBetweenSpirals };
            }
        }
    }

    private static IEnumerable<HazardStep> PlanSpiral(Boss boss, float startAngle, float turnDirection)
    {
        var traits = boss.Traits;
        for (var stepIndex = 0; stepIndex < StepsPerArm; stepIndex++)
        {
            var distance = FirstStepDistance + DistancePerStep * stepIndex;
            for (var armIndex = 0; armIndex < ArmCount; armIndex++)
            {
                var angle = startAngle + Mathf.Tau * armIndex / ArmCount + RadiansPerStep * stepIndex * turnDirection;
                var position = boss.GlobalPosition + Vector2.FromAngle(angle) * distance;
                if (!IsWalkable(boss, position))
                {
                    continue;
                }

                yield return new HazardStep(
                    stepIndex * SecondsBetweenSteps,
                    new BlastHazard(position, traits.BlastRadius, ImpactDelay, traits.BlastDamage));
            }
        }
    }
}
