using ArpgBase.Items;

namespace ArpgBase.Enemies;

public static class EnemyGold
{
    public static long CalculateGold(this EconomyDefinition economy, Enemy enemy, Random random)
    {
        return economy.CalculateGold(enemy.Level, economy.FindMultiplier(enemy), random);
    }

    public static bool IsDroppingGold(this EconomyDefinition economy, Enemy enemy, Random random)
    {
        if (enemy is Boss || enemy.IsElite)
        {
            return true;
        }

        return enemy.Definition.DropChance > 0f && random.NextSingle() < economy.GoldDropChance;
    }

    private static float FindMultiplier(this EconomyDefinition economy, Enemy enemy)
    {
        if (enemy is Boss)
        {
            return economy.BossGoldMultiplier;
        }

        return enemy.IsElite ? economy.EliteGoldMultiplier : 1f;
    }
}
