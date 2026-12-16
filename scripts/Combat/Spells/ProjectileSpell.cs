using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ProjectileSpell(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes) : ISpell
{
    private const float SplitArcRadians = 1.9f;
    private const float ReturnClearance = 26f;
    private const float SpreadStepRadians = 0.16f;
    private const float PierceImpactRadius = 14f;
    private const float MaximumSpreadRadians = 0.9f;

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
        switch (cast.Profile.Transformation)
        {
            case SkillTransformation.Ricochet:
                projectile.Impacted += (_, enemy) => StrikeThen(enemy, cast, secondaryStrikes.Ricochet);
                return;
            case SkillTransformation.Split:
                projectile.Impacted += (_, enemy) => StrikeThen(enemy, cast, Split);
                return;
        }

        if (cast.Profile.Skill.Kind == SkillKind.PiercingProjectile)
        {
            ConnectPiercing(projectile, cast);
            return;
        }

        projectile.Impacted += (position, _) => Explode(position, cast);
        projectile.Expired += position => Explode(position, cast);
    }

    private static bool IsPiercing(SkillProfile profile)
    {
        return profile.Skill.Kind == SkillKind.PiercingProjectile
            && profile.Transformation is not (SkillTransformation.Ricochet or SkillTransformation.Split);
    }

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
            skill.Element != Element.Physical);
    }

    private void Explode(Vector2 position, SkillCast cast)
    {
        toolkit.Explode(position, cast.Profile.Radius, cast, SpellToolkit.CreatePower(cast));
        switch (cast.Profile.Transformation)
        {
            case SkillTransformation.Cluster:
                secondaryStrikes.ScatterExplosions(position, cast);
                return;
            case SkillTransformation.ScorchedGround:
                secondaryStrikes.LeaveGround(position, cast);
                return;
        }
    }

    private void StrikeThen(Enemy? enemy, SkillCast cast, Action<Enemy, SkillCast> followUp)
    {
        if (enemy is null)
        {
            return;
        }

        ShowImpact(enemy.Center, cast);
        followUp(enemy, cast);
        toolkit.DamageDealer.Strike(enemy, cast.Caster, cast.Direction, SpellToolkit.CreatePower(cast));
    }

    private void Split(Enemy enemy, SkillCast cast)
    {
        secondaryStrikes.LaunchShards(new ShardBurst(enemy.Center, cast.Direction, SplitArcRadians, enemy), cast);
    }

    private void ConnectPiercing(Projectile projectile, SkillCast cast)
    {
        projectile.Impacted += (position, enemy) =>
        {
            toolkit.Effects.PlayImpact(position, PierceImpactRadius, ImpactStyles.For(cast.Profile.Skill));
            Pierce(position, enemy, cast, SpellToolkit.CreatePower(cast));
            if (enemy is null)
            {
                Return(position, cast);
            }
        };
        projectile.Expired += position => Return(position, cast);
    }

    private void Return(Vector2 position, SkillCast cast)
    {
        if (cast.Profile.Transformation != SkillTransformation.Returning)
        {
            return;
        }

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
