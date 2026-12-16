using ArpgBase.Skills;

namespace ArpgBase.Combat.Spells;

public sealed class SpellCaster
{
    private readonly Dictionary<SkillKind, ISpell> _spellsByKind;

    public SpellCaster(SpellToolkit toolkit)
    {
        var secondaryStrikes = new SecondaryStrikes(toolkit);
        var projectileSpell = new ProjectileSpell(toolkit, secondaryStrikes);
        var novaSpell = new NovaSpell(toolkit, secondaryStrikes);
        var areaSpell = new AreaSpell(toolkit);
        _spellsByKind = new Dictionary<SkillKind, ISpell>
        {
            [SkillKind.ExplosiveProjectile] = projectileSpell,
            [SkillKind.PiercingProjectile] = projectileSpell,
            [SkillKind.Chain] = new ChainSpell(toolkit, secondaryStrikes),
            [SkillKind.Nova] = novaSpell,
            [SkillKind.Shout] = novaSpell,
            [SkillKind.Leap] = new LeapSpell(novaSpell),
            [SkillKind.Flicker] = new FlickerSpell(toolkit, secondaryStrikes),
            [SkillKind.Cone] = new ConeSpell(toolkit, secondaryStrikes),
            [SkillKind.Smite] = new SmiteSpell(toolkit),
            [SkillKind.Rain] = new RainSpell(toolkit, secondaryStrikes),
            [SkillKind.Ground] = areaSpell,
            [SkillKind.Aura] = areaSpell,
            [SkillKind.Orb] = areaSpell,
            [SkillKind.Summon] = new MinionSpell(toolkit)
        };
    }

    public void Cast(SkillCast cast)
    {
        _spellsByKind[cast.Profile.Skill.Kind].Cast(cast);
    }
}
