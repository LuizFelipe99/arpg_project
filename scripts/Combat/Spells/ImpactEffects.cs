using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ImpactEffects(SpellToolkit toolkit, SecondaryStrikes secondaryStrikes)
{
    private const float PullRangeRatio = 1.5f;
    private const float PullSpeed = 520f;

    public void AffectStruck(IReadOnlyCollection<Enemy> struckEnemies, SkillCast cast)
    {
        if (struckEnemies.Count == 0)
        {
            return;
        }

        var profile = cast.Profile;
        if (profile.Has(SkillTransformation.BurstingTargets))
        {
            secondaryStrikes.BurstAround(struckEnemies, cast.FocusOn(SkillTransformation.BurstingTargets));
        }

        if (cast.Caster.IsEcho)
        {
            return;
        }

        foreach (var enemy in struckEnemies.Where(enemy => GodotObject.IsInstanceValid(enemy) && enemy.IsAlive))
        {
            ApplyStatuses(enemy, profile);
        }
    }

    public void AffectStruck(Enemy? struckEnemy, SkillCast cast)
    {
        if (struckEnemy is null)
        {
            return;
        }

        AffectStruck([struckEnemy], cast);
    }

    public void Erupt(Vector2 position, SkillCast cast)
    {
        var profile = cast.Profile;
        if (profile.Has(SkillTransformation.Cluster))
        {
            secondaryStrikes.ScatterExplosions(position, cast.FocusOn(SkillTransformation.Cluster));
        }

        if (profile.Has(SkillTransformation.ScorchedGround))
        {
            secondaryStrikes.LeaveGround(position, cast.FocusOn(SkillTransformation.ScorchedGround));
        }

        if (profile.Has(SkillTransformation.RadialShards))
        {
            secondaryStrikes.LaunchShards(
                new ShardBurst(position, cast.Direction, Mathf.Tau, null),
                cast.FocusOn(SkillTransformation.RadialShards));
        }

        if (profile.Has(SkillTransformation.Pulling))
        {
            PullToward(position, cast);
        }
    }

    private static void ApplyStatuses(Enemy enemy, SkillProfile profile)
    {
        if (profile.Has(SkillTransformation.Slowing))
        {
            enemy.Status.Chill(profile.FindPower(SkillTransformation.Slowing));
        }

        if (profile.Has(SkillTransformation.Stunning))
        {
            enemy.Status.Stun(profile.FindPower(SkillTransformation.Stunning));
        }

        if (profile.Has(SkillTransformation.Cursing))
        {
            enemy.Status.Curse(profile.FindPower(SkillTransformation.Cursing));
        }
    }

    private void PullToward(Vector2 position, SkillCast cast)
    {
        if (cast.Caster.IsEcho)
        {
            return;
        }

        var pullSpeed = PullSpeed * cast.Profile.FindPower(SkillTransformation.Pulling);
        foreach (var enemy in toolkit.Horde.FindWithin(position, cast.Profile.Radius * PullRangeRatio))
        {
            enemy.Drag(position, pullSpeed);
        }
    }
}
