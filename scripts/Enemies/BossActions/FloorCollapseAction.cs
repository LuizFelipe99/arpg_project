using ArpgBase.Combat.Hazards;
using Godot;

namespace ArpgBase.Enemies.BossActions;

public sealed class FloorCollapseAction : HazardSequenceAction
{
    private const float ImpactDelay = 1.3f;
    private const float SecondsBetweenStrips = 0.45f;
    private const float BlastSpacingRatio = 1.8f;

    protected override IEnumerable<HazardStep> PlanSteps(Boss boss, IEnemyTarget target)
    {
        var traits = boss.Traits;
        var stripWidth = traits.TormentRadius * 2f;
        var arena = boss.Layout.Bounds;
        var isHorizontal = boss.Random.Next(2) == 0;
        var stripCount = Mathf.CeilToInt((isHorizontal ? arena.Size.Y : arena.Size.X) / stripWidth);
        var safeStrip = PickSafeStrip(FindStrip(target.GlobalPosition, arena, isHorizontal, stripWidth), stripCount, boss.Random);
        var spacing = traits.TormentRadius * BlastSpacingRatio;
        for (var stripIndex = 0; stripIndex < stripCount; stripIndex++)
        {
            if (stripIndex == safeStrip)
            {
                continue;
            }

            var stripCenter = (stripIndex + 0.5f) * stripWidth;
            var stripLength = isHorizontal ? arena.Size.X : arena.Size.Y;
            for (var along = spacing / 2f; along < stripLength; along += spacing)
            {
                var position = arena.Position + (isHorizontal ? new Vector2(along, stripCenter) : new Vector2(stripCenter, along));
                if (!IsWalkable(boss, position))
                {
                    continue;
                }

                yield return new HazardStep(
                    stripIndex * SecondsBetweenStrips,
                    new BlastHazard(position, traits.TormentRadius, ImpactDelay, traits.TormentDamage));
            }
        }
    }

    private static int PickSafeStrip(int targetStrip, int stripCount, Random random)
    {
        var neighborStrip = targetStrip + (random.Next(2) == 0 ? 1 : -1);
        if (neighborStrip < 0 || neighborStrip >= stripCount)
        {
            return targetStrip * 2 - neighborStrip;
        }

        return neighborStrip;
    }

    private static int FindStrip(Vector2 position, Rect2 arena, bool isHorizontal, float stripWidth)
    {
        var offset = position - arena.Position;
        return Mathf.FloorToInt((isHorizontal ? offset.Y : offset.X) / stripWidth);
    }
}
