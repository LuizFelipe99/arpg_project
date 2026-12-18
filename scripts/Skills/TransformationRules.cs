namespace ArpgBase.Skills;

public static class TransformationRules
{
    public const int MaximumActivePaths = 2;

    private static readonly HashSet<(SkillTransformation, SkillTransformation)> ConflictingPairs =
    [
        (SkillTransformation.Focused, SkillTransformation.FullCircle),
        (SkillTransformation.Fork, SkillTransformation.SingleTarget),
        (SkillTransformation.Companion, SkillTransformation.Seeking),
        (SkillTransformation.Perpetual, SkillTransformation.FinalEruption)
    ];

    public static bool Conflicts(SkillTransformation first, SkillTransformation second)
    {
        return ConflictingPairs.Contains((first, second)) || ConflictingPairs.Contains((second, first));
    }
}
