using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class MinionSpell(SpellToolkit toolkit, ImpactEffects impactEffects) : ISpell
{
    private const float SummoningRadius = 48f;
    private const float SummoningSeconds = 0.8f;

    public void Cast(SkillCast cast)
    {
        cast.Caster.Minions.DismissAll();
        foreach (var squad in cast.Profile.Squads)
        {
            RaiseSquad(CreateSquadCast(cast, squad.Definition), squad);
        }
    }

    private void RaiseSquad(SkillCast cast, MinionSquad squad)
    {
        var palette = SpellToolkit.GetPalette(cast);
        var attack = CreateAttack(cast, squad.Definition);
        for (var index = 0; index < squad.Count; index++)
        {
            var minion = new Minion();
            minion.Initialize(cast, squad, attack, toolkit, CreateSlot(index, squad));
            toolkit.AddArea(minion);
            toolkit.Effects.ShowSpell(new SpellEffectSpec(
                SpellPainters.Summoning, minion.GlobalPosition, SummoningRadius, palette, SummoningSeconds));
        }
    }

    private static SkillCast CreateSquadCast(SkillCast cast, MinionDefinition definition)
    {
        var skill = cast.Profile.Skill;
        return cast with
        {
            Profile = cast.Profile with
            {
                Skill = skill with { Visual = definition.MissileVisual ?? skill.Visual },
                DamageMultiplier = cast.Profile.DamageMultiplier * definition.DamageRatio
            }
        };
    }

    private IMinionAttack CreateAttack(SkillCast cast, MinionDefinition definition)
    {
        return definition.IsRanged
            ? new RangedMinionAttack(cast, definition, toolkit, impactEffects)
            : new MeleeMinionAttack(cast, toolkit, impactEffects);
    }

    private static Vector2 CreateSlot(int index, MinionSquad squad)
    {
        var angle = Mathf.Tau * index / squad.Count + Mathf.DegToRad(squad.Definition.FormationDegrees);
        return Vector2.FromAngle(angle) * squad.Definition.FormationRadius;
    }
}
