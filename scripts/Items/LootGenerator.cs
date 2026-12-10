using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class LootGenerator(GameCatalog catalog, Random random)
{
    private const float PowerGrowthPerLevel = 0.12f;
    private const float EliteRarityWeightMultiplier = 4f;
    private const int MinimumBossAffixCount = 3;

    public ItemInstance Generate(int itemLevel, LootQuality quality, float rarityBonus)
    {
        var slots = Enum.GetValues<EquipmentSlot>();
        var slot = slots[random.Next(slots.Length)];
        var classGroups = catalog.Items.Where(item => item.Slot == slot).GroupBy(item => item.ClassId).ToList();
        var candidates = classGroups[random.Next(classGroups.Count)].ToList();
        var definition = candidates[random.Next(candidates.Count)];
        var rarity = random.PickWeighted(
            catalog.Rarities, candidate => CalculateRarityWeight(candidate, quality, rarityBonus));
        return Create(definition, rarity, itemLevel);
    }

    public ItemInstance Create(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        var statRolls = new List<StatRoll> { RollStat(definition.BaseStat, rarity, itemLevel) };
        statRolls.AddRange(RollAffixes(definition, rarity, itemLevel));
        return new ItemInstance(Guid.NewGuid(), definition.Id, rarity.Id, itemLevel, statRolls);
    }

    private static bool IsCompatible(AffixDefinition affix, ItemDefinition definition)
    {
        return affix.ClassId is null || definition.ClassId is null || affix.ClassId == definition.ClassId;
    }

    private static float CalculateRarityWeight(RarityDefinition rarity, LootQuality quality, float rarityBonus)
    {
        var weight = rarity.Weight * (1f + rarityBonus * rarity.AffixCount);
        return quality switch
        {
            LootQuality.Boss => rarity.AffixCount >= MinimumBossAffixCount ? weight : 0f,
            LootQuality.Elite when rarity.AffixCount > 0 => weight * EliteRarityWeightMultiplier,
            _ => weight
        };
    }

    private IEnumerable<StatRoll> RollAffixes(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        var availableAffixes = catalog.Affixes
            .Where(affix => affix.Slots.Contains(definition.Slot) && IsCompatible(affix, definition))
            .ToList();
        var affixCount = Math.Min(rarity.AffixCount, availableAffixes.Count);

        for (var affixIndex = 0; affixIndex < affixCount; affixIndex++)
        {
            var selectedAffix = random.PickWeighted(availableAffixes, affix => affix.Weight);
            availableAffixes.Remove(selectedAffix);
            yield return RollStat(selectedAffix.Range, rarity, itemLevel);
        }
    }

    private StatRoll RollStat(StatRange range, RarityDefinition rarity, int itemLevel)
    {
        var rolledValue = range.Minimum + (range.Maximum - range.Minimum) * random.NextSingle();
        if (!range.ScalesWithLevel)
        {
            return new StatRoll(range.Stat, MathF.Round(rolledValue, 3));
        }

        var levelMultiplier = 1f + PowerGrowthPerLevel * (itemLevel - 1);
        var scaledValue = rolledValue * levelMultiplier * rarity.PowerMultiplier;
        return new StatRoll(range.Stat, MathF.Max(1f, MathF.Round(scaledValue)));
    }
}
