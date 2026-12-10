namespace ArpgBase.Players;

public static class ExperienceScaling
{
    private const int ToleratedLevelGap = 2;
    private const float PenaltyPerLevel = 0.12f;
    private const float MinimumRatio = 0.05f;

    public static float CalculateRatio(int characterLevel, int enemyLevel)
    {
        var excessLevels = Math.Max(0, characterLevel - enemyLevel - ToleratedLevelGap);
        return Math.Max(MinimumRatio, 1f - PenaltyPerLevel * excessLevels);
    }
}
