namespace ArpgBase.Items;

public enum EssenceEffect
{
    RerollAffixes,
    RerollValues,
    OpenSocket,
    SealSocket,
    AnchorAffix,
    MutateAffix,
    AscendRarity,
    BindSet
}

public sealed record EssenceDefinition(
    string Id,
    string Name,
    string ShortName,
    string Summary,
    EssenceEffect Effect,
    string Description,
    string IconPath,
    string ColorHex,
    float GoldCost,
    float EliteDropChance,
    float BossDropChance,
    int StackLimit,
    float RiftBossDropChance = 0f)
{
    public bool RequiresAffixChoice => Effect is EssenceEffect.AnchorAffix or EssenceEffect.MutateAffix;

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
