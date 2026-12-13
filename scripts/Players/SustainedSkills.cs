using ArpgBase.Skills;

namespace ArpgBase.Players;

public sealed class SustainedSkills
{
    private readonly Dictionary<string, SustainedSkill> _activeSkills = [];
    private HashSet<int> _heldSlots = [];

    public bool IsActive(string skillId) => _activeSkills.ContainsKey(skillId);

    public bool WasHeld(int slotIndex) => _heldSlots.Contains(slotIndex);

    public void RememberHeld(IEnumerable<int> slotIndexes)
    {
        _heldSlots = [.. slotIndexes];
    }

    public void Schedule(SkillDefinition skill, float secondsToRenewal)
    {
        _activeSkills[skill.Id] = new SustainedSkill(skill, secondsToRenewal);
    }

    public float Stop(string skillId)
    {
        return _activeSkills.Remove(skillId, out var stoppedSkill) ? Math.Max(0f, stoppedSkill.SecondsToRenewal) : 0f;
    }

    public void Clear()
    {
        _activeSkills.Clear();
    }

    public List<SkillDefinition> Advance(float elapsedSeconds)
    {
        var dueSkills = new List<SkillDefinition>();
        foreach (var (skillId, sustainedSkill) in _activeSkills.ToList())
        {
            var secondsToRenewal = sustainedSkill.SecondsToRenewal - elapsedSeconds;
            _activeSkills[skillId] = sustainedSkill with { SecondsToRenewal = secondsToRenewal };
            if (secondsToRenewal <= 0f)
            {
                dueSkills.Add(sustainedSkill.Skill);
            }
        }

        return dueSkills;
    }

    private sealed record SustainedSkill(SkillDefinition Skill, float SecondsToRenewal);
}
