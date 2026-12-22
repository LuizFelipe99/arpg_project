using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class SporeBloomAction : HazardSequenceAction
{
    private const int RingCount = 4;
    private const float FirstRingRadius = 150f;
    private const float RingSpacing = 135f;
    private const float BurstDelay = 1.2f;
    private const float SecondsBetweenRings = 0.6f;

    protected override IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target)
    {
        var traits = boss.Traits;
        for (var ringIndex = 0; ringIndex < RingCount; ringIndex++)
        {
            var ringRadius = FirstRingRadius + ringIndex * RingSpacing;
            var burstCount = Mathf.Max(6, Mathf.CeilToInt(Mathf.Tau * ringRadius / (traits.TormentRadius * 1.7f)));
            var positions = Enumerable.Range(0, burstCount)
                .Select(burstIndex => boss.GlobalPosition + Vector2.FromAngle(Mathf.Tau * burstIndex / burstCount) * ringRadius)
                .Where(position => IsWalkable(boss, position))
                .ToList();
            if (positions.Count == 0)
            {
                continue;
            }

            yield return new HazardStep(
                ringIndex * SecondsBetweenRings,
                new SporeBurstHazard(positions, traits.TormentRadius, BurstDelay, traits.TormentDamage));
        }
    }
}
