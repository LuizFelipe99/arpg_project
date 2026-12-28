using ArpgBase.Skills;

namespace ArpgBase.Combat.Spells;

public sealed class SpellCaster
{
    private readonly Dictionary<SkillKind, ISpell> _spellsByKind;

    public SpellCaster(SpellToolkit toolkit)
    {
        var secondaryStrikes = new SecondaryStrikes(toolkit);
        var impactEffects = new ImpactEffects(toolkit, secondaryStrikes);
        var projectileSpell = new ProjectileSpell(toolkit, secondaryStrikes, impactEffects);
        var novaSpell = new NovaSpell(toolkit, impactEffects);
        var areaSpell = new AreaSpell(toolkit, impactEffects);
        Minions = new MinionSpell(toolkit, impactEffects);
        _spellsByKind = new Dictionary<SkillKind, ISpell>
        {
            [SkillKind.ExplosiveProjectile] = projectileSpell,
            [SkillKind.PiercingProjectile] = projectileSpell,
            [SkillKind.Chain] = new ChainSpell(toolkit, impactEffects),
            [SkillKind.Nova] = novaSpell,
            [SkillKind.Shout] = novaSpell,
            [SkillKind.Leap] = new LeapSpell(toolkit, novaSpell),
            [SkillKind.Flicker] = new FlickerSpell(toolkit, impactEffects),
            [SkillKind.Cone] = new ConeSpell(toolkit, impactEffects),
            [SkillKind.Smite] = new SmiteSpell(toolkit, impactEffects),
            [SkillKind.Rain] = new RainSpell(toolkit, secondaryStrikes, impactEffects),
            [SkillKind.Ground] = areaSpell,
            [SkillKind.Aura] = areaSpell,
            [SkillKind.Orb] = areaSpell,
            [SkillKind.Summon] = Minions
        };
    }

    public MinionSpell Minions { get; }

    public void Cast(SkillCast cast)
    {
        _spellsByKind[cast.Profile.Skill.Kind].Cast(cast);
    }
}
