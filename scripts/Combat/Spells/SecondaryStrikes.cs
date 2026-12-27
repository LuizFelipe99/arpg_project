using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class SecondaryStrikes(SpellToolkit toolkit)
{
    private const float ScatterRange = 240f;
    private const float ScatterDistanceRatio = 1.6f;
    private const float ScatterRadiusRatio = 0.55f;
    private const float RicochetRange = 290f;
    private const float BounceRange = 320f;
    private const float BounceRadiusRatio = 0.8f;
    private const float GroundRadiusRatio = 0.85f;
    private const float GroundPulseInterval = 0.5f;
    private const float TargetBurstRadius = 90f;
    private const float FragmentRange = 320f;
    private const float ShardSpeed = 640f;
    private const float ShardLifetime = 0.5f;
    private const float ShardScale = 1f;

    public void ScatterExplosions(Vector2 position, SkillCast cast)
    {
        var emberCount = cast.Profile.TransformationCount;
        var targets = toolkit.FindNearest(position, ScatterRange).Take(emberCount).ToList();
        for (var emberIndex = 0; emberIndex < emberCount; emberIndex++)
        {
            var target = targets.ElementAtOrDefault(emberIndex);
            var landingOffset = Vector2.FromAngle(Mathf.Tau * emberIndex / emberCount)
                * cast.Profile.Radius * ScatterDistanceRatio;
            var ember = toolkit.SendBolt(position, target?.Center ?? position + landingOffset, target, cast);
            ember.Arrived += (landingPosition, _) => toolkit.Explode(
                landingPosition,
                cast.Profile.Radius * ScatterRadiusRatio,
                cast,
                SpellToolkit.CreateSecondaryPower(cast));
        }
    }

    public void Ricochet(Enemy struckEnemy, SkillCast cast)
    {
        ContinueRicochet(struckEnemy.Center, [struckEnemy], cast.Profile.TransformationCount, cast);
    }

    public void Bounce(Vector2 position, SkillCast cast)
    {
        var struckEnemies = toolkit.FindNearest(position, 1f).Take(1).ToHashSet();
        ContinueBounce(position, struckEnemies, cast.Profile.TransformationCount, cast);
    }

    public void LeaveGround(Vector2 position, SkillCast cast)
    {
        var radius = cast.Profile.Radius * GroundRadiusRatio;
        var ground = new SpellArea();
        ground.Initialize(new SpellAreaSpec(
            SkillKind.Ground,
            radius,
            cast.Profile.TransformationCount,
            GroundPulseInterval,
            SpellToolkit.GetPalette(cast),
            0f,
            cast.Profile.Skill.Element == Element.Physical ? Element.Fire : cast.Profile.Skill.Element));
        ground.Position = position;
        ground.Pulsed += pulsePosition =>
            toolkit.StrikeWithin(pulsePosition, radius, cast, SpellToolkit.CreateSecondaryPower(cast));
        toolkit.AddArea(ground);
    }

    public void BurstAround(IReadOnlyCollection<Enemy> struckEnemies, SkillCast cast)
    {
        var power = SpellToolkit.CreateSecondaryPower(cast) with { SkipsEffect = true };
        foreach (var struckEnemy in struckEnemies)
        {
            var center = struckEnemy.Center;
            toolkit.Effects.ShowExplosion(center, TargetBurstRadius, SpellToolkit.GetPalette(cast));
            foreach (var neighbor in toolkit.Horde.FindWithin(center, TargetBurstRadius))
            {
                if (neighbor != struckEnemy)
                {
                    toolkit.DamageDealer.Strike(
                        neighbor, cast.Caster, center.DirectionTo(neighbor.Center), power);
                }
            }
        }
    }

    public void SendFragments(Vector2 position, SkillCast cast)
    {
        var targets = toolkit.FindNearest(position, FragmentRange).Skip(1).Take(cast.Profile.TransformationCount);
        foreach (var target in targets)
        {
            toolkit.SendBolt(position, target, cast).Arrived += (_, enemy) => StrikeArrival(enemy, position, cast);
        }
    }

    public void LaunchShards(ShardBurst burst, SkillCast cast)
    {
        var shardCount = cast.Profile.TransformationCount;
        for (var shardIndex = 0; shardIndex < shardCount; shardIndex++)
        {
            var angle = burst.ArcRadians * shardIndex / burst.CountIntervals(shardCount) - burst.StartRadians;
            var direction = burst.Direction.Rotated(angle);
            var shard = toolkit.LaunchProjectile(new ProjectileSpec(
                burst.Origin, direction, ShardSpeed, ShardLifetime, ShardScale, SpellToolkit.GetPalette(cast), true)
            {
                Visual = cast.Profile.Skill.Visual,
                Element = cast.Profile.Skill.Element
            });
            shard.Ignore(burst.IgnoredEnemy);
            shard.Impacted += (_, enemy) => StrikeArrival(enemy, burst.Origin, cast);
        }
    }

    private void ContinueRicochet(Vector2 position, HashSet<Enemy> struckEnemies, int remainingJumps, SkillCast cast)
    {
        if (remainingJumps <= 0 || FindUnstruck(position, RicochetRange, struckEnemies) is not { } target)
        {
            return;
        }

        struckEnemies.Add(target);
        toolkit.SendBolt(position, target, cast).Arrived += (arrivalPosition, enemy) =>
        {
            StrikeArrival(enemy, position, cast);
            toolkit.Effects.EmitBurst(arrivalPosition, SpellToolkit.GetPalette(cast).Main, 8, 240f);
            ContinueRicochet(arrivalPosition, struckEnemies, remainingJumps - 1, cast);
        };
    }

    private void ContinueBounce(Vector2 position, HashSet<Enemy> struckEnemies, int remainingBounces, SkillCast cast)
    {
        if (remainingBounces <= 0 || FindUnstruck(position, BounceRange, struckEnemies) is not { } target)
        {
            return;
        }

        struckEnemies.Add(target);
        toolkit.SendBolt(position, target, cast).Arrived += (arrivalPosition, _) =>
        {
            toolkit.Explode(
                arrivalPosition,
                cast.Profile.Radius * BounceRadiusRatio,
                cast,
                SpellToolkit.CreateSecondaryPower(cast));
            ContinueBounce(arrivalPosition, struckEnemies, remainingBounces - 1, cast);
        };
    }

    private Enemy? FindUnstruck(Vector2 position, float range, HashSet<Enemy> struckEnemies)
    {
        return toolkit.FindNearest(position, range).FirstOrDefault(enemy => !struckEnemies.Contains(enemy));
    }

    private void StrikeArrival(Enemy? enemy, Vector2 origin, SkillCast cast)
    {
        if (enemy is null)
        {
            return;
        }

        toolkit.DamageDealer.Strike(
            enemy, cast.Caster, origin.DirectionTo(enemy.Center), SpellToolkit.CreateSecondaryPower(cast));
    }
}

public readonly record struct ShardBurst(Vector2 Origin, Vector2 Direction, float ArcRadians, Enemy? IgnoredEnemy)
{
    private bool IsFullCircle => ArcRadians >= Mathf.Tau;

    public float StartRadians => IsFullCircle ? 0f : ArcRadians / 2f;

    public int CountIntervals(int shardCount) => IsFullCircle ? shardCount : Math.Max(1, shardCount - 1);
}
