using ArpgBase.Core;
using ArpgBase.World;

namespace ArpgBase.Items;

public sealed class LootGenerator(GameCatalog catalog, Random random)
{
    private const float EliteRarityWeightMultiplier = 4f;
    private const int MinimumBossAffixCount = 3;

    public ItemInstance Generate(int itemLevel, LootQuality quality, float rarityBonus)
    {
        return Generate(itemLevel, quality, rarityBonus, null);
    }

    public ItemInstance Generate(int itemLevel, LootQuality quality, float rarityBonus, LootSpecialty? specialty)
    {
        var definition = PickBaseItem(specialty);
        var rarity = random.PickWeighted(
            catalog.Rarities, candidate => CalculateRarityWeight(candidate, quality, rarityBonus));
        return Create(definition, rarity, itemLevel);
    }

    public ItemInstance GenerateWithRarity(int itemLevel, RarityDefinition rarity)
    {
        return Create(PickBaseItem(null), rarity, itemLevel);
    }

    private ItemDefinition PickBaseItem(LootSpecialty? specialty)
    {
        var slot = random.PickWeighted(Enum.GetValues<EquipmentSlot>(), candidate => WeighSlot(candidate, specialty));
        var classGroups = catalog.Items
            .Where(item => item.Slot == slot && !item.IsUnique)
            .GroupBy(item => item.ClassId)
            .ToList();
        var candidates = classGroups[random.Next(classGroups.Count)].ToList();
        return candidates[random.Next(candidates.Count)];
    }

    public ItemInstance GenerateForSlot(
        int itemLevel, LootQuality quality, float rarityBonus, EquipmentSlot slot, Func<ItemDefinition, bool> isUsable)
    {
        var candidates = catalog.Items.Where(item => item.Slot == slot && !item.IsUnique && isUsable(item)).ToList();
        if (candidates.Count == 0)
        {
            candidates = catalog.Items.Where(item => item.Slot == slot && !item.IsUnique).ToList();
        }

        var definition = candidates[random.Next(candidates.Count)];
        var rarity = random.PickWeighted(
            catalog.Rarities, candidate => CalculateRarityWeight(candidate, quality, rarityBonus));
        return Create(definition, rarity, itemLevel);
    }

    private static float WeighSlot(EquipmentSlot slot, LootSpecialty? specialty)
    {
        return specialty is not null && specialty.Slots.Contains(slot) ? specialty.WeightMultiplier : 1f;
    }

    public ItemInstance Create(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        var statRolls = new List<StatRoll> { RollStat(definition.BaseStat, rarity, itemLevel) };
        statRolls.AddRange(RollAffixes(definition, rarity, itemLevel));
        var socketCount = random.Next(rarity.MaximumSockets + 1);
        return new ItemInstance(Guid.NewGuid(), definition.Id, rarity.Id, itemLevel, statRolls, socketCount);
    }

    public GemDefinition RollGem()
    {
        var rules = catalog.GemRules;
        var type = rules.Types[random.Next(rules.Types.Count)];
        var qualityIndexes = Enumerable.Range(0, rules.Qualities.Count).ToList();
        var qualityIndex = random.PickWeighted(qualityIndexes, index => rules.Qualities[index].DropWeight);
        return catalog.GetGem(GemDefinition.CreateId(type.Id, qualityIndex));
    }

    public IEnumerable<StatRoll> RollAffixes(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        return RollAffixes(definition, rarity, itemLevel, rarity.AffixCount);
    }

    public StatRoll RollAffix(IReadOnlyList<AffixDefinition> candidates, RarityDefinition rarity, int itemLevel)
    {
        var selectedAffix = random.PickWeighted(candidates, affix => affix.Weight);
        return RollStat(selectedAffix.Range, rarity, itemLevel);
    }

    public IEnumerable<StatRoll> RollAffixes(
        ItemDefinition definition,
        RarityDefinition rarity,
        int itemLevel,
        int affixCount)
    {
        return RollAffixes(definition, rarity, itemLevel, affixCount, new HashSet<StatType>());
    }

    public IEnumerable<StatRoll> RollAffixes(
        ItemDefinition definition,
        RarityDefinition rarity,
        int itemLevel,
        int affixCount,
        IReadOnlySet<StatType> excludedStats)
    {
        var availableAffixes = ListAvailableAffixes(definition, rarity)
            .Where(affix => !excludedStats.Contains(affix.Range.Stat))
            .ToList();

        for (var affixIndex = 0; affixIndex < affixCount && availableAffixes.Count > 0; affixIndex++)
        {
            var selectedAffix = random.PickWeighted(availableAffixes, affix => affix.Weight);
            availableAffixes.RemoveAll(affix => affix.Range.Stat == selectedAffix.Range.Stat);
            yield return RollStat(selectedAffix.Range, rarity, itemLevel);
        }
    }

    public List<AffixDefinition> ListAvailableAffixes(ItemDefinition definition, RarityDefinition rarity)
    {
        return catalog.Affixes
            .Where(affix => affix.CanRollOn(definition) && affix.Range.Stat != definition.BaseStat.Stat)
            .Where(affix => ReachesMinimumRarity(affix, rarity))
            .Where(affix => MatchesWeaponElement(affix, definition))
            .ToList();
    }

    private static bool MatchesWeaponElement(AffixDefinition affix, ItemDefinition definition)
    {
        if (definition.Slot != EquipmentSlot.Weapon || definition.Element is not { } weaponElement)
        {
            return true;
        }

        var affixElement = ElementStats.FindSkillLevelElement(affix.Range.Stat);
        return affixElement is null || affixElement == weaponElement;
    }

    private bool ReachesMinimumRarity(AffixDefinition affix, RarityDefinition rarity)
    {
        if (affix.MinimumRarityId is null)
        {
            return true;
        }

        var rarityOrder = catalog.Rarities.Select(candidate => candidate.Id).ToList();
        return rarityOrder.IndexOf(rarity.Id) >= rarityOrder.IndexOf(affix.MinimumRarityId);
    }

    public StatRoll RollStat(StatRange range, RarityDefinition rarity, int itemLevel)
    {
        var rollRatio = rarity.MinimumRoll + (1f - rarity.MinimumRoll) * random.NextSingle();
        var rolledValue = range.Minimum + (range.Maximum - range.Minimum) * rollRatio;
        return new StatRoll(range.Stat, StatScaling.Scale(range, rarity, itemLevel, rolledValue));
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
}
