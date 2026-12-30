using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class SpellToolkit(
    DamageDealer damageDealer,
    EnemyHorde horde,
    CombatEffects effects,
    Random random,
    Func<ProjectileSpec, Projectile> launchProjectile,
    Action<Node2D> addArea)
{
    private const float AimedCastRange = 520f;
    private const float ReachClearance = 4f;

    public DamageDealer DamageDealer => damageDealer;
    public EnemyHorde Horde => horde;
    public CombatEffects Effects => effects;
    public Random Random => random;

    public static Vector2 ClampAim(SkillCast cast)
    {
        if (cast.Profile.Skill.IsCenteredOnCaster)
        {
            return cast.Caster.GlobalPosition;
        }

        return cast.Origin + (cast.AimPosition - cast.Origin).LimitLength(FindCastRange(cast));
    }

    public static float FindCastRange(SkillCast cast)
    {
        var targetRange = cast.Profile.Skill.TargetRange;
        return targetRange > 0f ? targetRange : AimedCastRange;
    }

    public static HitPower CreatePower(SkillCast cast)
    {
        return cast.Profile.CreateHitPower(cast.Caster.Character.Stats.SkillDamageBonus);
    }

    public static HitPower CreateSecondaryPower(SkillCast cast)
    {
        var power = CreatePower(cast);
        return power with { Multiplier = power.Multiplier * cast.Profile.TransformationPower };
    }

    public static ElementPalette GetPalette(SkillCast cast)
    {
        return cast.Caster.Character.GetPalette(cast.Profile.Skill.Element);
    }

    public Projectile LaunchProjectile(ProjectileSpec spec) => launchProjectile(spec);

    public void AddArea(Node2D area) => addArea(area);

    public IEnumerable<Enemy> FindNearest(Vector2 position, float radius)
    {
        return horde.FindWithin(position, radius).OrderBy(enemy => enemy.Center.DistanceSquaredTo(position));
    }

    public IReadOnlyList<Enemy> Explode(Vector2 position, float radius, SkillCast cast, HitPower power)
    {
        effects.PlayImpact(position, radius, ImpactStyles.For(cast.Profile.Skill), GetPalette(cast));
        return StrikeWithin(position, radius, cast, power);
    }

    public IReadOnlyList<Enemy> StrikeWithin(Vector2 position, float radius, SkillCast cast, HitPower power)
    {
        return Strike(horde.FindWithin(position, radius).ToList(), position, cast, power);
    }

    public IReadOnlyList<Enemy> StrikeReachable(Vector2 position, float radius, SkillCast cast, HitPower power)
    {
        var reachableEnemies = horde.FindWithin(position, radius).Where(enemy => CanReach(position, enemy)).ToList();
        return Strike(reachableEnemies, position, cast, power);
    }

    public bool CanReach(Vector2 position, Enemy enemy)
    {
        return horde.HasClearPath(position, enemy.GlobalPosition, ReachClearance);
    }

    public bool IsPathClear(Vector2 start, Vector2 end) => horde.HasClearPath(start, end, ReachClearance);

    private IReadOnlyList<Enemy> Strike(
        IReadOnlyList<Enemy> struckEnemies, Vector2 position, SkillCast cast, HitPower power)
    {
        foreach (var enemy in struckEnemies)
        {
            damageDealer.Strike(enemy, cast.Caster, position.DirectionTo(enemy.Center), power);
        }

        return struckEnemies;
    }

    public HomingBolt SendBolt(Vector2 origin, Enemy target, SkillCast cast)
    {
        return SendBolt(origin, target.Center, target, cast);
    }

    public HomingBolt SendBolt(Vector2 origin, Vector2 destination, Enemy? target, SkillCast cast)
    {
        var bolt = new HomingBolt();
        bolt.Initialize(origin, destination, target, cast);
        addArea(bolt);
        return bolt;
    }

    public void Repeat(int count, float interval, Action action)
    {
        var echo = new SpellEcho();
        echo.Initialize(count, interval, action);
        addArea(echo);
    }
}
