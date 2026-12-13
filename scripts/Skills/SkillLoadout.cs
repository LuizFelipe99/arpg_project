namespace ArpgBase.Skills;

public sealed class SkillLoadout
{
    public const int SlotCount = 5;

    private readonly string?[] _skillIds = new string?[SlotCount];

    public SkillLoadout(IReadOnlyList<string?> savedSkillIds)
    {
        Load(savedSkillIds);
    }

    public void Load(IReadOnlyList<string?> savedSkillIds)
    {
        Array.Clear(_skillIds);
        for (var slotIndex = 0; slotIndex < Math.Min(SlotCount, savedSkillIds.Count); slotIndex++)
        {
            _skillIds[slotIndex] = savedSkillIds[slotIndex];
        }
    }

    public IReadOnlyList<string?> SkillIds => _skillIds;

    public int? FindSlot(string skillId)
    {
        var slotIndex = Array.IndexOf(_skillIds, skillId);
        return slotIndex < 0 ? null : slotIndex;
    }

    public void Assign(int slotIndex, string skillId)
    {
        if (FindSlot(skillId) is { } previousSlotIndex)
        {
            _skillIds[previousSlotIndex] = _skillIds[slotIndex];
        }

        _skillIds[slotIndex] = skillId;
    }

    public void AssignToFreeSlot(string skillId, Func<string, bool> isLearned)
    {
        if (FindSlot(skillId) is not null)
        {
            return;
        }

        var freeSlotIndex = Array.FindIndex(_skillIds, assignedId => assignedId is null || !isLearned(assignedId));
        if (freeSlotIndex < 0)
        {
            return;
        }

        _skillIds[freeSlotIndex] = skillId;
    }
}
