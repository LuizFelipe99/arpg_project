using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ConeSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float HalfAngleRadians = 0.55f;
    private const float FocusedHalfAngleRadians = 0.13f;
    private const float EruptionDistanceRatio = 0.6f;
    private const float BreathSeconds = 0.8f;
    private const float StrikeSeconds = 0.42f;

    public void Cast(SkillCast cast)
    {
        var shape = new ConeShape(cast.Origin, cast.Direction, cast.Profile.Radius, FindHalfAngle(cast.Profile));
        var struckEnemies = toolkit.Horde.FindWithin(shape.Origin, shape.Range)
            .Where(enemy => shape.Contains(enemy))
            .ToList();
        ShowBreath(shape, cast);
        foreach (var enemy in struckEnemies)
        {
            var direction = shape.Origin.DirectionTo(enemy.Center);
            toolkit.DamageDealer.Strike(enemy, cast.Caster, direction, SpellToolkit.CreatePower(cast));
        }

        impactEffects.AffectStruck(struckEnemies, cast);
        impactEffects.Erupt(FindEruptionPoint(shape, cast.Profile), cast);
    }

    private static Vector2 FindEruptionPoint(ConeShape shape, SkillProfile profile)
    {
        return profile.Has(SkillTransformation.FullCircle)
            ? shape.Origin
            : shape.Origin + shape.Direction * shape.Range * EruptionDistanceRatio;
    }

    private static float FindHalfAngle(SkillProfile profile)
    {
        if (profile.Has(SkillTransformation.FullCircle))
        {
            return Mathf.Pi;
        }

        return profile.Has(SkillTransformation.Focused) ? FocusedHalfAngleRadians : HalfAngleRadians;
    }

    private void ShowBreath(ConeShape shape, SkillCast cast)
    {
        var skill = cast.Profile.Skill;
        var palette = SpellToolkit.GetPalette(cast);
        if (SpellPainters.ForCone(skill) is not { } painter)
        {
            toolkit.Effects.ShowSlash(shape, palette);
            return;
        }

        if (cast.Profile.Has(SkillTransformation.FullCircle))
        {
            painter = SpellPainters.ForWave(skill);
        }
        else if (cast.Profile.Has(SkillTransformation.Focused))
        {
            painter = SpellPainters.Thrust;
        }

        toolkit.Effects.ShowSpell(new SpellEffectSpec(
            painter, shape.Origin, shape.Range, palette, IsBreath(skill) ? BreathSeconds : StrikeSeconds, shape.Direction.Angle()));
    }

    private static bool IsBreath(SkillDefinition skill) => skill.Element is not (Element.Physical or Element.Death);
}
