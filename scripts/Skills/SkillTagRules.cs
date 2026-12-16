using ArpgBase.Combat;

namespace ArpgBase.Skills;

public static class SkillTagRules
{
    public static IEnumerable<string> FindProblems(SkillDefinition skill)
    {
        var speedTags = (skill.Tags ?? []).Count(tag => tag is SkillTag.Attack or SkillTag.Spell);
        if (speedTags != 1)
        {
            yield return $"{skill.Id}: precisa de exatamente uma tag Attack ou Spell";
        }

        if (!skill.HasTag(ToTag(skill.Element)))
        {
            yield return $"{skill.Id}: falta a tag do elemento {skill.Element}";
        }

        if (skill.ArmorDamageRatio > 0f && !skill.HasTag(SkillTag.Armor))
        {
            yield return $"{skill.Id}: soma armadura ao dano e precisa da tag Armor";
        }
    }

    public static SkillTag ToTag(Element element) => Enum.Parse<SkillTag>(element.ToString());

    public static float CalculateDamageScale(SkillDefinition skill, IReadOnlyList<SkillTagBalance> balances)
    {
        return balances
            .Where(balance => skill.HasTag(balance.Tag))
            .Aggregate(1f, (scale, balance) => scale * balance.DamageMultiplier);
    }
}
