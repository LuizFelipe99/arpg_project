using ArpgBase.Combat.Visuals;
using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ProjectileSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes, ImpactEffects impactEffects)
    : ISpell
{
    private const float SplitArcRadians = 1.9f;
    private const float ReturnClearance = 26f;
    private const float SpreadStepRadians = 0.16f;
    private const float PierceImpactRadius = 14f;
    private const float MaximumSpreadRadians = 0.9f;
    private const float BlastSeconds = 0.6f;

    public void Cast(SkillCast cast)
    {
        foreach (var direction in SpreadDirections(cast.Direction, cast.Profile.Count))
        {
            Launch(cast with { Direction = direction });
        }
    }

    private static IEnumerable<Vector2> SpreadDirections(Vector2 direction, int count)
    {
        if (count <= 1)
        {
            yield return direction;
            yield break;
        }

        var arc = Math.Min(MaximumSpreadRadians, SpreadStepRadians * (count - 1));
        for (var index = 0; index < count; index++)
        {
            yield return direction.Rotated(-arc / 2f + arc * index / (count - 1));
        }
    }

    private void Launch(SkillCast cast)
    {
        var projectile = toolkit.LaunchProjectile(CreateSpec(cast, cast.Origin, cast.Direction));
        if (IsPiercing(cast.Profile))
        {
            ConnectPiercing(projectile, cast);
            return;
        }

        projectile.Impacted += (position, enemy) => Explode(position, enemy, cast);
        projectile.Expired += position => Explode(position, null, cast);
    }

    private static bool IsPiercing(SkillProfile profile) => profile.Skill.Kind == SkillKind.PiercingProjectile;

    private static ProjectileSpec CreateSpec(SkillCast cast, Vector2 origin, Vector2 direction)
    {
        var skill = cast.Profile.Skill;
        return new ProjectileSpec(
            origin,
            direction,
            skill.ProjectileSpeed,
            skill.ProjectileLifetime,
            skill.ProjectileScale,
            SpellToolkit.GetPalette(cast),
            IsPiercing(cast.Profile),
            skill.HasTag(SkillTag.Arrow) ? ProjectileLook.Arrow : ProjectileLook.Orb,
            skill.Element != Element.Physical)
        {
            Visual = skill.Visual,
            Element = skill.Element
        };
    }

    private void Explode(Vector2 position, Enemy? directEnemy, SkillCast cast)
    {
        toolkit.Effects.ShowWave(new SpellEffectSpec(
            SpellPainters.ForBlast(cast.Profile.Skill.Element), position, cast.Profile.Radius, SpellToolkit.GetPalette(cast), BlastSeconds));
        var struckEnemies = toolkit.Explode(position, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        impactEffects.AffectStruck(struckEnemies, cast);
        impactEffects.Erupt(position, cast);
        if (directEnemy is not null)
        {
            ContinueFrom(directEnemy, cast);
        }
    }

    private void ContinueFrom(Enemy enemy, SkillCast cast)
    {
        if (cast.Profile.Has(SkillTransformation.Ricochet))
        {
            secondaryStrikes.Ricochet(enemy, cast.FocusOn(SkillTransformation.Ricochet));
        }

        if (cast.Profile.Has(SkillTransformation.Split))
        {
            secondaryStrikes.LaunchShards(
                new ShardBurst(enemy.Center, cast.Direction, SplitArcRadians, enemy),
                cast.FocusOn(SkillTransformation.Split));
        }
    }

    private void ConnectPiercing(Projectile projectile, SkillCast cast)
    {
        var hasStruckEnemy = false;
        projectile.Impacted += (position, enemy) =>
        {
            toolkit.Effects.PlayImpact(position, PierceImpactRadius, ImpactStyles.For(cast.Profile.Skill), SpellToolkit.GetPalette(cast));
            Pierce(position, enemy, cast, SpellToolkit.CreatePower(cast));
            if (enemy is null)
            {
                Return(position, cast);
                return;
            }

            impactEffects.AffectStruck(enemy, cast);
            if (hasStruckEnemy)
            {
                return;
            }

            hasStruckEnemy = true;
            impactEffects.Erupt(position, cast);
            ContinueFrom(enemy, cast);
        };
        projectile.Expired += position => Return(position, cast);
    }

    private void Return(Vector2 position, SkillCast originalCast)
    {
        if (!originalCast.Profile.Has(SkillTransformation.Returning))
        {
            return;
        }

        var cast = originalCast.FocusOn(SkillTransformation.Returning);

        var direction = position.DirectionTo(cast.Caster.GlobalPosition);
        var origin = position + direction * ReturnClearance;
        var flightSeconds = origin.DistanceTo(cast.Caster.GlobalPosition) / cast.Profile.Skill.ProjectileSpeed;
        var projectile = toolkit.LaunchProjectile(
            CreateSpec(cast, origin, direction) with { LifetimeSeconds = flightSeconds });
        projectile.Impacted += (impactPosition, enemy) =>
            Pierce(impactPosition, enemy, cast, SpellToolkit.CreateSecondaryPower(cast));
    }

    private void Pierce(Vector2 position, Enemy? enemy, SkillCast cast, HitPower power)
    {
        ShowImpact(position, cast);
        if (enemy is null)
        {
            return;
        }

        toolkit.DamageDealer.Strike(enemy, cast.Caster, cast.Direction, power);
    }

    private void ShowImpact(Vector2 position, SkillCast cast)
    {
        toolkit.Effects.EmitBurst(position, SpellToolkit.GetPalette(cast).Main, 8, 220f);
    }
}
