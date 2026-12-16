using ArpgBase.Skills;

namespace ArpgBase.Interface;

public static class SkillTagNames
{
    private static readonly Dictionary<SkillTag, string> NamesByTag = new()
    {
        [SkillTag.Attack] = "Ataque",
        [SkillTag.Spell] = "Feitiço",
        [SkillTag.Physical] = "Físico",
        [SkillTag.Fire] = "Fogo",
        [SkillTag.Ice] = "Gelo",
        [SkillTag.Lightning] = "Raio",
        [SkillTag.Poison] = "Veneno",
        [SkillTag.Death] = "Morte",
        [SkillTag.Arcane] = "Arcano",
        [SkillTag.Projectile] = "Projétil",
        [SkillTag.Arrow] = "Flecha",
        [SkillTag.Area] = "Área",
        [SkillTag.Melee] = "Corpo a corpo",
        [SkillTag.Chain] = "Salto",
        [SkillTag.Duration] = "Duração",
        [SkillTag.Movement] = "Movimento",
        [SkillTag.Buff] = "Bônus",
        [SkillTag.Minion] = "Lacaio",
        [SkillTag.Armor] = "Armadura"
    };

    public static string Describe(SkillDefinition skill)
    {
        return string.Join(" · ", (skill.Tags ?? []).Select(tag => NamesByTag[tag]));
    }
}
