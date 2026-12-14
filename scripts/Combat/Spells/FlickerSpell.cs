using ArpgBase.Enemies;
using ArpgBase.Players;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, ISpell landingSpell) : ISpell
{
    private const float SearchRadius = 260f;
    private const float FlickerRange = 480f;
    private const float ArrivalDistance = 26f;
    private const float JumpInterval = 0.07f;

    public void Cast(SkillCast cast)
    {
        var struckEnemies = new HashSet<Enemy>();
        if (FindTarget(cast.Caster, cast.AimPosition, struckEnemies) is not { } target)
        {
            landingSpell.Cast(cast);
            return;
        }

        if (cast.Profile.Transformation != SkillTransformation.ChainingTargets)
        {
            cast.Caster.Vanish(JumpInterval);
            FlickerTo(target, cast, struckEnemies);
            landingSpell.Cast(cast with { Origin = cast.Caster.GlobalPosition });
            return;
        }

        var extraJumps = cast.Profile.TransformationCount;
        var sequenceSeconds = JumpInterval * (extraJumps + 1);
        cast.Caster.Vanish(sequenceSeconds);
        StrikeQuietly(target, cast, struckEnemies);
        toolkit.Repeat(extraJumps, JumpInterval, () => FlickerAgain(cast, struckEnemies));
        toolkit.Repeat(1, sequenceSeconds, () => ShowFinish(cast));
    }

    private void FlickerAgain(SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        if (!cast.Caster.IsAlive
            || FindTarget(cast.Caster, cast.Caster.GlobalPosition, struckEnemies) is not { } target)
        {
            return;
        }

        StrikeQuietly(target, cast, struckEnemies);
    }

    private void StrikeQuietly(Enemy target, SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        FlickerTo(target, cast, struckEnemies);
        toolkit.StrikeWithin(cast.Caster.GlobalPosition, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
    }

    private void FlickerTo(Enemy target, SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        struckEnemies.Add(target);
        var targetPosition = target.GlobalPosition;
        var casterPosition = cast.Caster.GlobalPosition;
        var side = casterPosition.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(casterPosition);
        var arrival = targetPosition + side * ArrivalDistance;
        toolkit.Effects.ShowTrail(casterPosition, arrival, SpellToolkit.GetPalette(cast));
        cast.Caster.Blink(arrival);
    }

    private void ShowFinish(SkillCast cast)
    {
        if (!cast.Caster.IsAlive)
        {
            return;
        }

        toolkit.Effects.ShowExplosion(cast.Caster.GlobalPosition, cast.Profile.Radius, SpellToolkit.GetPalette(cast));
    }

    private Enemy? FindTarget(Player caster, Vector2 searchCenter, HashSet<Enemy> struckEnemies)
    {
        return toolkit.FindNearest(searchCenter, SearchRadius)
            .FirstOrDefault(enemy => enemy.IsAlive
                && !struckEnemies.Contains(enemy)
                && enemy.GlobalPosition.DistanceTo(caster.GlobalPosition) <= FlickerRange
                && caster.Camera.CanSee(enemy.GlobalPosition));
    }
}
