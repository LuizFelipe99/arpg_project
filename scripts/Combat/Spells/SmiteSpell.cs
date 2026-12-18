using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class SmiteSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float EchoInterval = 0.5f;
    private const float JudgementInterval = 0.12f;
    private static readonly Vector2 SkyOffset = new(40f, -320f);

    public void Cast(SkillCast cast)
    {
        Unleash(cast, SpellToolkit.CreatePower(cast));
        if (!cast.Profile.Has(SkillTransformation.Echo))
        {
            return;
        }

        var echoCast = cast.FocusOn(SkillTransformation.Echo);
        toolkit.Repeat(
            echoCast.Profile.TransformationCount,
            EchoInterval,
            () => Unleash(cast, SpellToolkit.CreateSecondaryPower(echoCast)));
    }

    private void Unleash(SkillCast cast, HitPower power)
    {
        if (cast.Profile.Has(SkillTransformation.SingleTarget))
        {
            Judge(cast, power);
            return;
        }

        var targets = toolkit.FindNearest(cast.Caster.GlobalPosition, cast.Profile.Radius)
            .Take(cast.Profile.Count)
            .ToList();
        foreach (var enemy in targets)
        {
            StrikeAndChain(enemy, cast, power);
        }
    }

    private void Judge(SkillCast cast, HitPower power)
    {
        var strongestEnemy = toolkit.Horde.FindWithin(cast.Caster.GlobalPosition, cast.Profile.Radius)
            .MaxBy(enemy => enemy.MaximumHealth);
        if (strongestEnemy is null)
        {
            return;
        }

        StrikeAndChain(strongestEnemy, cast, power);
        var judgementCast = cast.FocusOn(SkillTransformation.SingleTarget);
        toolkit.Repeat(
            judgementCast.Profile.TransformationCount,
            JudgementInterval,
            () => StrikeFromSky(strongestEnemy, cast, SpellToolkit.CreateSecondaryPower(judgementCast)));
    }

    private void StrikeAndChain(Enemy enemy, SkillCast cast, HitPower power)
    {
        if (!StrikeFromSky(enemy, cast, power))
        {
            return;
        }

        impactEffects.Erupt(enemy.Center, cast);
        if (!cast.Profile.Has(SkillTransformation.ChainingTargets))
        {
            return;
        }

        var chainCast = cast.FocusOn(SkillTransformation.ChainingTargets);
        var chainedEnemies = toolkit.DamageDealer.ChainFrom(
            enemy,
            cast.Caster,
            new ChainPath(chainCast.Profile.TransformationCount),
            SpellToolkit.CreateSecondaryPower(chainCast));
        impactEffects.AffectStruck(chainedEnemies.Where(chained => chained != enemy).ToList(), cast);
    }

    private bool StrikeFromSky(Enemy enemy, SkillCast cast, HitPower power)
    {
        if (!GodotObject.IsInstanceValid(enemy) || !enemy.IsAlive)
        {
            return false;
        }

        var palette = SpellToolkit.GetPalette(cast);
        toolkit.Effects.ShowBolt(enemy.Center + SkyOffset, enemy.Center, palette);
        toolkit.Effects.EmitBurst(enemy.Center, palette.Main, 8, 260f);
        toolkit.DamageDealer.Strike(enemy, cast.Caster, Vector2.Down, power);
        impactEffects.AffectStruck(enemy, cast);
        return true;
    }
}
