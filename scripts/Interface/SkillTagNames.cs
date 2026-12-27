using ArpgBase.Skills;

namespace ArpgBase.Interface;

public static class SkillTagNames
{
    private static readonly Dictionary<SkillTag, string> NamesByTag = new()
    {
        [SkillTag.Attack] = Localizable("Ataque"),
        [SkillTag.Spell] = Localizable("Feitiço"),
        [SkillTag.Physical] = Localizable("Físico"),
        [SkillTag.Fire] = Localizable("Fogo"),
        [SkillTag.Ice] = Localizable("Gelo"),
        [SkillTag.Lightning] = Localizable("Raio"),
        [SkillTag.Poison] = Localizable("Veneno"),
        [SkillTag.Death] = Localizable("Morte"),
        [SkillTag.Arcane] = Localizable("Arcano"),
        [SkillTag.Projectile] = Localizable("Projétil"),
        [SkillTag.Arrow] = Localizable("Flecha"),
        [SkillTag.Area] = Localizable("Área"),
        [SkillTag.Melee] = Localizable("Corpo a corpo"),
        [SkillTag.Chain] = Localizable("Salto"),
        [SkillTag.Duration] = Localizable("Duração"),
        [SkillTag.Movement] = Localizable("Movimento"),
        [SkillTag.Buff] = Localizable("Bônus"),
        [SkillTag.Minion] = Localizable("Lacaio"),
        [SkillTag.Armor] = Localizable("Armadura")
    };

    public static string Describe(SkillDefinition skill)
    {
        return string.Join(" · ", (skill.Tags ?? []).Select(tag => Localize(NamesByTag[tag])));
    }
}
