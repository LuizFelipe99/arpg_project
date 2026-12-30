namespace ArpgBase.Players;

public sealed record ExperienceGapRules(int ToleratedLevelGap, float PenaltyPerLevel, float MinimumRatio)
{
    public float CalculateRatio(int characterLevel, int enemyLevel)
    {
        var excessLevels = Math.Max(0, characterLevel - enemyLevel - ToleratedLevelGap);
        return Math.Max(MinimumRatio, 1f - PenaltyPerLevel * excessLevels);
    }
}
