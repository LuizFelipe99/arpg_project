namespace ArpgBase.Skills;

public sealed class SkillTreeAccess(
    IReadOnlyList<SkillTreeDefinition> trees,
    string ownClassId,
    IReadOnlyList<TreeUnlockRule> rules,
    SkillBook book,
    Func<int> readLevel,
    Func<string, bool> hasReachedZone)
{
    public bool IsOwn(SkillTreeDefinition tree) => tree.ClassId == ownClassId;

    public bool IsActive(SkillTreeDefinition tree) => IsOwn(tree) || IsStarted(tree);

    public bool CanEnter(SkillTreeDefinition tree)
    {
        return IsOwn(tree) || IsStarted(tree) || CountStartedExtraTrees() < CountAllowedExtraTrees();
    }

    public string? DescribeLock(SkillTreeDefinition tree)
    {
        if (CanEnter(tree))
        {
            return null;
        }

        var nextRule = rules.Skip(CountAllowedExtraTrees()).FirstOrDefault();
        return nextRule is null
            ? Localize("Bloqueada: você já escolheu suas árvores extras")
            : Localize($"Bloqueada: {nextRule.Requirement}");
    }

    public string? DescribeChoice(SkillTreeDefinition tree)
    {
        return !IsOwn(tree) && !IsStarted(tree) && CanEnter(tree)
            ? Localize("Liberada: investir aqui escolhe esta árvore")
            : null;
    }

    private bool IsStarted(SkillTreeDefinition tree) => tree.Nodes.Any(node => book.GetRank(node.Id) > 0);

    private int CountStartedExtraTrees() => trees.Count(tree => !IsOwn(tree) && IsStarted(tree));

    private int CountAllowedExtraTrees()
    {
        return rules.Count(rule => readLevel() >= rule.Level || hasReachedZone(rule.ZoneId));
    }
}
