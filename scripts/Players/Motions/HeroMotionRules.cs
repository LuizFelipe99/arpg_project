using ArpgBase.Combat;
using ArpgBase.Skills;

namespace ArpgBase.Players.Motions;

public sealed record HeroMotionRules(
    IReadOnlyList<HeroMotion> Motions,
    IReadOnlyDictionary<string, string> SkillMotions,
    IReadOnlyList<string> MeleeAttack,
    IReadOnlyList<string> BowAttack,
    IReadOnlyList<string> MagicAttack)
{
    private readonly Dictionary<string, HeroMotion> _motionsById = Motions.ToDictionary(motion => motion.Id);

    public HeroMotion? FindForSkill(SkillDefinition skill)
    {
        return SkillMotions.TryGetValue(skill.Id, out var motionId) ? _motionsById.GetValueOrDefault(motionId) : null;
    }

    public HeroMotion GetForAttack(CharacterClass characterClass, int attackIndex)
    {
        var motionIds = FindAttackSequence(characterClass);
        return _motionsById[motionIds[attackIndex % motionIds.Count]];
    }

    private IReadOnlyList<string> FindAttackSequence(CharacterClass characterClass)
    {
        if (characterClass.IsMelee)
        {
            return MeleeAttack;
        }

        return characterClass.ProjectileLook == ProjectileLook.Arrow ? BowAttack : MagicAttack;
    }
}
