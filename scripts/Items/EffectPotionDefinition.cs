namespace ArpgBase.Items;

public sealed record EffectPotionDefinition(
    string Id,
    string Name,
    StatType Stat,
    float Bonus,
    float Duration,
    long Price,
    string ColorHex,
    string IconPath);

public sealed record EffectPotionRules(
    int MaximumCharges,
    int ChargesPerUse,
    int ChargesPerKill,
    int ChargesPerEliteKill,
    int ChargesPerBossTenth,
    IReadOnlyList<StatType> StartingStats,
    IReadOnlyList<EffectPotionDefinition> Potions)
{
    public EffectPotionDefinition? Find(string? potionId) => Potions.FirstOrDefault(potion => potion.Id == potionId);
}
