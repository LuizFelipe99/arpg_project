using ArpgBase.Enemies;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class SmiteSpell(SpellToolkit toolkit) : ISpell
{
    private const float EchoInterval = 0.5f;
    private const float JudgementInterval = 0.12f;

    private static readonly Vector2 SkyOffset = new(40f, -320f);

    public void Cast(SkillCast cast)
    {
        var profile = cast.Profile;
        if (profile.Transformation == SkillTransformation.SingleTarget)
        {
            Judge(cast);
            return;
        }

        StrikeAround(cast, SpellToolkit.CreatePower(cast));
        if (profile.Transformation == SkillTransformation.Echo)
        {
            toolkit.Repeat(
                profile.TransformationCount,
                EchoInterval,
                () => StrikeAround(cast, SpellToolkit.CreateSecondaryPower(cast)));
        }
    }

    private void Judge(SkillCast cast)
    {
        var strongestEnemy = toolkit.Horde.FindWithin(cast.Caster.GlobalPosition, cast.Profile.Radius)
            .MaxBy(enemy => enemy.MaximumHealth);
        if (strongestEnemy is null)
        {
            return;
        }

        StrikeFromSky(strongestEnemy, cast, SpellToolkit.CreatePower(cast));
        toolkit.Repeat(
            cast.Profile.TransformationCount,
            JudgementInterval,
            () => StrikeFromSky(strongestEnemy, cast, SpellToolkit.CreateSecondaryPower(cast)));
    }

    private void StrikeAround(SkillCast cast, HitPower power)
    {
        var targets = toolkit.FindNearest(cast.Caster.GlobalPosition, cast.Profile.Radius)
            .Take(cast.Profile.Count)
            .ToList();
        foreach (var enemy in targets)
        {
            StrikeFromSky(enemy, cast, power);
            if (cast.Profile.Transformation == SkillTransformation.ChainingTargets)
            {
                toolkit.DamageDealer.ChainFrom(
                    enemy,
                    cast.Caster,
                    new ChainPath(cast.Profile.TransformationCount),
                    SpellToolkit.CreateSecondaryPower(cast));
            }
        }
    }

    private void StrikeFromSky(Enemy enemy, SkillCast cast, HitPower power)
    {
        if (!GodotObject.IsInstanceValid(enemy) || !enemy.IsAlive)
        {
            return;
        }

        var palette = SpellToolkit.GetPalette(cast);
        toolkit.Effects.ShowBolt(enemy.Center + SkyOffset, enemy.Center, palette);
        toolkit.Effects.EmitBurst(enemy.Center, palette.Main, 8, 260f);
        toolkit.DamageDealer.Strike(enemy, cast.Caster, Vector2.Down, power);
    }
}
