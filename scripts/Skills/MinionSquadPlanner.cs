using ArpgBase.Items;

namespace ArpgBase.Skills;

public sealed class MinionSquadPlanner(
    IReadOnlyList<MinionDefinition> definitions,
    Func<StatType, float> readStatBonus,
    Func<bool> hasEternalMinions)
{
    public SkillProfile Arrange(SkillProfile profile)
    {
        if (profile.Skill.Kind != SkillKind.Summon)
        {
            return profile;
        }

        return profile with
        {
            DamageMultiplier = profile.DamageMultiplier * (1f + readStatBonus(StatType.MinionDamage)),
            HasEternalMinions = hasEternalMinions(),
            Squads = definitions
                .Select(definition => CreateSquad(profile, definition))
                .Where(squad => squad.Count > 0)
                .ToList()
        };
    }

    private MinionSquad CreateSquad(SkillProfile profile, MinionDefinition definition)
    {
        var raisedCount = definition.IsRaisedBySkill ? profile.Count : 0;
        var paceBonus = profile.FindPower(SkillTransformation.Swift) + readStatBonus(StatType.MinionAttackSpeed);
        return new MinionSquad(
            definition,
            raisedCount + (int)MathF.Round(readStatBonus(definition.CountStat)),
            profile.Skill.MinionHealthRatio * definition.HealthRatio * (1f + readStatBonus(StatType.MinionHealth)),
            definition.AttackPace * (1f + paceBonus));
    }
}
