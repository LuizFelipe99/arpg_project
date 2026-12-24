using ArpgBase.Combat.Visuals;
using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class SmiteSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float EchoInterval = 0.5f;
    private const float JudgementInterval = 0.12f;
    private const float CutsRadius = 46f;
    private const float CutsSeconds = 0.45f;
    private const float HammerRadius = 58f;
    private const float HammerSeconds = 0.6f;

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
            new ChainPath(chainCast.Profile.TransformationCount, Visual: cast.Profile.Skill.Visual),
            SpellToolkit.CreateSecondaryPower(chainCast));
        impactEffects.AffectStruck(chainedEnemies.Where(chained => chained != enemy).ToList(), cast);
    }

    private void ShowStrike(Vector2 target, SkillCast cast)
    {
        var palette = SpellToolkit.GetPalette(cast);
        var skill = cast.Profile.Skill;
        switch (skill.Visual)
        {
            case SkillVisual.Arrow:
                toolkit.Effects.ShowLink(cast.Origin, target, palette, skill.Visual, skill.Element);
                break;
            case SkillVisual.Blade:
                toolkit.Effects.ShowSpell(
                    new SpellEffectSpec(SpellPainters.Cuts, target, CutsRadius, palette, CutsSeconds));
                break;
            case SkillVisual.Shield:
                toolkit.Effects.ShowSpell(
                    new SpellEffectSpec(SpellPainters.Hammer, target, HammerRadius, palette, HammerSeconds));
                break;
            default:
                toolkit.Effects.ShowBolt(target + SkyOffset, target, palette);
                break;
        }
    }

    private bool StrikeFromSky(Enemy enemy, SkillCast cast, HitPower power)
    {
        if (!GodotObject.IsInstanceValid(enemy) || !enemy.IsAlive)
        {
            return false;
        }

        var palette = SpellToolkit.GetPalette(cast);
        ShowStrike(enemy.Center, cast);
        toolkit.Effects.EmitBurst(enemy.Center, palette.Main, 8, 260f);
        toolkit.DamageDealer.Strike(enemy, cast.Caster, Vector2.Down, power);
        impactEffects.AffectStruck(enemy, cast);
        return true;
    }
}
