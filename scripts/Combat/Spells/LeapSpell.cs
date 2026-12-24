using ArpgBase.Combat.Visuals;
using ArpgBase.Skills;
using Godot;

namespace ArpgBase.Combat.Spells;

public sealed class LeapSpell(SpellToolkit toolkit, ISpell landingSpell) : ISpell
{
    private const float LeapRange = 280f;
    private const float TakeoffRadius = 42f;
    private const float TakeoffSeconds = 0.5f;

    public void Cast(SkillCast cast)
    {
        var caster = cast.Caster;
        var offset = (cast.AimPosition - caster.GlobalPosition).LimitLength(LeapRange);
        var palette = SpellToolkit.GetPalette(cast);
        toolkit.Effects.ShowSpell(new SpellEffectSpec(
            FindTakeoff(cast.Profile.Skill), caster.GlobalPosition, TakeoffRadius, palette, TakeoffSeconds));
        caster.Leap(offset, cast.Profile.Skill.ProjectileSpeed, () => landingSpell.Cast(cast));
        if (caster.IsEcho)
        {
            return;
        }

        var trail = new LeapTrail();
        trail.Initialize(caster, palette);
        toolkit.AddArea(trail);
    }

    private static IEffectPainter FindTakeoff(SkillDefinition skill)
    {
        return skill.Element == Element.Physical ? SpellPainters.Dusty : SpellPainters.ForWave(skill);
    }
}
