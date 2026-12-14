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
    private const int BurstParticleCount = 10;
    private const float BurstSpeed = 220f;

    public void Cast(SkillCast cast)
    {
        var struckEnemies = new HashSet<Enemy>();
        if (FindTarget(cast.Caster, cast.AimPosition, struckEnemies) is not { } target)
        {
            landingSpell.Cast(cast);
            return;
        }

        var extraJumps = cast.Profile.Transformation == SkillTransformation.ChainingTargets
            ? cast.Profile.TransformationCount
            : 0;
        var palette = SpellToolkit.GetPalette(cast);
        toolkit.Effects.EmitBurst(cast.Caster.GlobalPosition, palette.Main, BurstParticleCount, BurstSpeed);
        cast.Caster.Vanish(JumpInterval * (extraJumps + 1));
        StrikeFrom(target, cast, struckEnemies);
        if (extraJumps == 0)
        {
            return;
        }

        toolkit.Repeat(extraJumps, JumpInterval, () => FlickerAgain(cast, struckEnemies));
    }

    private void FlickerAgain(SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        var casterPosition = cast.Caster.GlobalPosition;
        if (!cast.Caster.IsAlive || FindTarget(cast.Caster, casterPosition, struckEnemies) is not { } target)
        {
            return;
        }

        StrikeFrom(target, cast, struckEnemies);
    }

    private void StrikeFrom(Enemy target, SkillCast cast, HashSet<Enemy> struckEnemies)
    {
        struckEnemies.Add(target);
        var palette = SpellToolkit.GetPalette(cast);
        var targetPosition = target.GlobalPosition;
        var casterPosition = cast.Caster.GlobalPosition;
        var side = casterPosition.IsEqualApprox(targetPosition)
            ? Vector2.Left
            : targetPosition.DirectionTo(casterPosition);
        var arrival = targetPosition + side * ArrivalDistance;
        toolkit.Effects.ShowBolt(casterPosition, arrival, palette);
        cast.Caster.Blink(arrival);
        toolkit.Effects.EmitBurst(arrival, palette.Main, BurstParticleCount, BurstSpeed);
        landingSpell.Cast(cast);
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
