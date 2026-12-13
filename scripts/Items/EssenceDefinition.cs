namespace ArpgBase.Items;

public enum EssenceEffect
{
    RerollAffixes,
    RerollValues,
    OpenSocket,
    SealSocket
}

public sealed record EssenceDefinition(
    string Id,
    string Name,
    EssenceEffect Effect,
    string Description,
    string IconPath,
    string ColorHex,
    float GoldCost,
    float EliteDropChance,
    float BossDropChance,
    int StackLimit)
{
    public float GetDropChance(LootQuality quality)
    {
        return quality switch
        {
            LootQuality.Elite => EliteDropChance,
            LootQuality.Boss => BossDropChance,
            _ => 0f
        };
    }
}
