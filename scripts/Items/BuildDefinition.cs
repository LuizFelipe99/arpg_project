using ArpgBase.Combat;

namespace ArpgBase.Items;

public sealed record BuildDefinition(
    string Id,
    string Name,
    string Suffix,
    string ClassId,
    Element Element,
    string Description,
    IReadOnlyList<StatType> FocusStats,
    IReadOnlyList<string> BaseItemIds,
    IReadOnlyList<SetTier> Tiers)
{
    public ItemDefinition CreateItem(ItemDefinition baseItem, string affixClassId)
    {
        return baseItem with
        {
            Id = CreateItemId(baseItem),
            Name = $"{baseItem.Name} {Suffix}",
            ClassId = ClassId,
            AffixClassId = affixClassId,
            Build = this,
            BaseItemId = baseItem.Id
        };
    }

    public bool IsMadeFrom(ItemDefinition buildItem, ItemDefinition baseItem) => buildItem.Id == CreateItemId(baseItem);

    private string CreateItemId(ItemDefinition baseItem) => $"build_{Id}_{baseItem.Id}";
}

public sealed record BossBuildDrop(string EnemyId, float DropChance, IReadOnlyList<string> BuildIds);

public sealed record BuildRules(
    float WorldDropChance,
    int MinimumWorldLevel,
    int MinimumAffixCount,
    float FocusedAffixRatio,
    IReadOnlyList<BossBuildDrop> Bosses,
    IReadOnlyList<BuildDefinition> Builds)
{
    public BossBuildDrop? FindBossDrop(string enemyId) => Bosses.FirstOrDefault(boss => boss.EnemyId == enemyId);

    public int CountFocusedAffixes(int affixCount) => (int)MathF.Ceiling(affixCount * FocusedAffixRatio);
}
