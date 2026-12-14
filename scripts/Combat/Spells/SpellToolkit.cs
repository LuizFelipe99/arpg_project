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

    public DamageDealer DamageDealer => damageDealer;
    public EnemyHorde Horde => horde;
    public CombatEffects Effects => effects;
    public Random Random => random;

    public static Vector2 ClampAim(SkillCast cast)
    {
        return cast.Origin + (cast.AimPosition - cast.Origin).LimitLength(AimedCastRange);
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

    public void Explode(Vector2 position, float radius, SkillCast cast, HitPower power)
    {
        var palette = GetPalette(cast);
        if (effects.ShowExplosion(position, radius, palette))
        {
            effects.EmitBurst(position, palette.Main, 16, radius * 4f);
            effects.EmitBurst(position, palette.Edge, 10, radius * 3f);
        }

        StrikeWithin(position, radius, cast, power);
    }

    public void StrikeWithin(Vector2 position, float radius, SkillCast cast, HitPower power)
    {
        foreach (var enemy in horde.FindWithin(position, radius))
        {
            damageDealer.Strike(enemy, cast.Caster, position.DirectionTo(enemy.Center), power);
        }
    }

    public void SlowWithin(Vector2 position, SkillCast cast)
    {
        if (cast.Caster.IsEcho)
        {
            return;
        }

        foreach (var enemy in horde.FindWithin(position, cast.Profile.Radius))
        {
            enemy.Status.Chill(cast.Profile.TransformationPower);
        }
    }

    public HomingBolt SendBolt(Vector2 origin, Enemy target, SkillCast cast)
    {
        return SendBolt(origin, target.Center, target, cast);
    }

    public HomingBolt SendBolt(Vector2 origin, Vector2 destination, Enemy? target, SkillCast cast)
    {
        var bolt = new HomingBolt();
        bolt.Initialize(origin, destination, target, GetPalette(cast));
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
