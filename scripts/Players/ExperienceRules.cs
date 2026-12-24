using ArpgBase.Enemies;
using ArpgBase.World;

namespace ArpgBase.Players;

public static class ExperienceRules
{
    private const float GrowthPerLevel = 0.15f;
    private const float EliteMultiplier = 6f;

    public static float CalculateReward(EnemyDefinition enemy, int level, DifficultyDefinition difficulty, bool isElite)
    {
        return enemy.Experience
            * (1f + GrowthPerLevel * (level - 1))
            * difficulty.ExperienceMultiplier
            * (isElite ? EliteMultiplier : 1f);
    }
}
