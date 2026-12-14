using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class FlickerSpell(SpellToolkit toolkit, ISpell landingSpell) : ISpell
{
    private const float SearchRadius = 260f;
    private const float FlickerRange = 480f;
    private const float ArrivalDistance = 26f;
    private const float ChainInterval = 0.16f;

    public void Cast(SkillCast cast)
    {
        var struckEnemies = new HashSet<Enemy>();
        if (FindTarget(cast.Caster.GlobalPosition, cast.AimPosition, struckEnemies) is not { } target)
        {
            landingSpell.Cast(cast);
            return;
        }

        StrikeFrom(target, cast, struckEnemies);
        if (cast.Profile.Transformation != SkillTransformation.ChainingTargets)
        {
            return;
        }

        toolkit.Repeat(cast.Profile.TransformationCount, ChainInterval, () => FlickerAgain(cast, struckEnemies));
    }

    private void FlickerAgain(SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        var casterPosition = cast.Caster.GlobalPosition;
        if (!cast.Caster.IsAlive || FindTarget(casterPosition, casterPosition, struckEnemies) is not { } target)
        {
            return;
        }

        StrikeFrom(target, cast, struckEnemies);
    }

    private void StrikeFrom(Enemy target, SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        struckEnemies.Add(target);
        var targetPosition = target.GlobalPosition;
        var casterPosition = cast.Caster.GlobalPosition;
        var side = casterPosition.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(casterPosition);
        cast.Caster.Blink(targetPosition + side * ArrivalDistance);
        toolkit.Effects.EmitBurst(casterPosition, SpellToolkit.GetPalette(cast).Main, 12, 260f);
        landingSpell.Cast(cast);
    }

    private Enemy? FindTarget(Vector2 casterPosition, Vector2 searchCenter, HashSet<Enemy> struckEnemies)
    {
        return toolkit.FindNearest(searchCenter, SearchRadius)
            .FirstOrDefault(enemy => enemy.IsAlive
                && !struckEnemies.Contains(enemy)
                && enemy.GlobalPosition.DistanceTo(casterPosition) <= FlickerRange);
    }
}
