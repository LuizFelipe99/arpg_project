using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class ConeSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float HalfAngleRadians = 0.55f;
    private const float FocusedHalfAngleRadians = 0.13f;
    private const float EruptionDistanceRatio = 0.6f;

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
        var palette = SpellToolkit.GetPalette(cast);
        if (cast.Profile.Skill.Element == Element.Physical)
        {
            toolkit.Effects.ShowSlash(shape, palette);
            return;
        }

        if (!cast.Profile.Has(SkillTransformation.FullCircle))
        {
            toolkit.Effects.ShowCone(shape, palette);
            return;
        }

        toolkit.Effects.ShowExplosion(shape.Origin, shape.Range, palette);
        toolkit.Effects.EmitBurst(shape.Origin, palette.Main, 40, shape.Range * 4f);
    }
}
