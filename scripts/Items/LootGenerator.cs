using ArpgBase.Core;
using ArpgBase.World;

namespace ArpgBase.Items;

public sealed class LootGenerator(GameCatalog catalog, Random random)
{
    private const float EliteRarityWeightMultiplier = 4f;
    private const int MinimumBossAffixCount = 3;

    private static readonly HashSet<StatType> NoStats = [];

    public ItemInstance Generate(int itemLevel, LootQuality quality, float rarityBonus)
    {
        return Generate(itemLevel, quality, rarityBonus, null);
    }

    public ItemInstance Generate(int itemLevel, LootQuality quality, float rarityBonus, LootSpecialty? specialty)
    {
        var rarity = RollRarity(itemLevel, quality, rarityBonus);
        return Create(PickWorldItem(specialty, rarity, itemLevel), rarity, itemLevel);
    }

    public ItemInstance GenerateWithRarity(int itemLevel, RarityDefinition rarity)
    {
        return Create(PickWorldItem(null, rarity, itemLevel), rarity, itemLevel);
    }

    public ItemInstance? GenerateBossBuildItem(string bossEnemyId, int itemLevel, float rarityBonus)
    {
        var candidates = catalog.FindBossBuildItems(bossEnemyId);
        var drop = catalog.BuildRules.FindBossDrop(bossEnemyId);
        if (candidates.Count == 0 || drop is null || random.NextSingle() >= drop.DropChance)
        {
            return null;
        }

        var buildId = drop.BuildIds[random.Next(drop.BuildIds.Count)];
        var buildItems = candidates.Where(item => item.Build!.Id == buildId).ToList();
        var definition = buildItems[random.Next(buildItems.Count)];
        return Create(definition, RollRarity(itemLevel, LootQuality.Boss, rarityBonus), itemLevel);
    }

    private RarityDefinition RollRarity(int itemLevel, LootQuality quality, float rarityBonus)
    {
        return random.PickWeighted(
            catalog.Rarities, candidate => CalculateRarityWeight(candidate, itemLevel, quality, rarityBonus));
    }

    private ItemDefinition PickWorldItem(LootSpecialty? specialty, RarityDefinition rarity, int itemLevel)
    {
        var baseItem = PickBaseItem(specialty);
        var rules = catalog.BuildRules;
        if (itemLevel < rules.MinimumWorldLevel
            || rarity.AffixCount < rules.MinimumAffixCount
            || random.NextSingle() >= rules.WorldDropChance)
        {
            return baseItem;
        }

        var buildVersions = ListBuildVersions(baseItem);
        return buildVersions.Count == 0 ? baseItem : buildVersions[random.Next(buildVersions.Count)];
    }

    private List<ItemDefinition> ListBuildVersions(ItemDefinition baseItem)
    {
        if (baseItem.FamilyId is not { } familyId)
        {
            return catalog.BuildItems.Where(item => item.Build!.IsMadeFrom(item, baseItem)).ToList();
        }

        var classIds = catalog.ListFamilyClasses(familyId).Select(characterClass => characterClass.Id).ToHashSet();
        return catalog.BuildItems.Where(item => item.Slot == baseItem.Slot && classIds.Contains(item.Build!.ClassId)).ToList();
    }

    private ItemDefinition PickBaseItem(LootSpecialty? specialty)
    {
        var slot = random.PickWeighted(Enum.GetValues<EquipmentSlot>(), candidate => WeighSlot(candidate, specialty));
        var classGroups = catalog.Items
            .Where(item => item.Slot == slot && !item.IsExclusive)
            .GroupBy(item => item.ClassId)
            .ToList();
        var candidates = classGroups[random.Next(classGroups.Count)].ToList();
        return candidates[random.Next(candidates.Count)];
    }

    public ItemInstance GenerateForSlot(
        int itemLevel, LootQuality quality, float rarityBonus, EquipmentSlot slot, Func<ItemDefinition, bool> isUsable)
    {
        return GenerateForSlot(itemLevel, RollRarity(itemLevel, quality, rarityBonus), slot, isUsable);
    }

    public ItemInstance GenerateForSlot(
        int itemLevel, RarityDefinition rarity, EquipmentSlot slot, Func<ItemDefinition, bool> isUsable)
    {
        var candidates = catalog.Items.Where(item => item.Slot == slot && !item.IsExclusive && isUsable(item)).ToList();
        if (candidates.Count == 0)
        {
            candidates = catalog.Items.Where(item => item.Slot == slot && !item.IsExclusive).ToList();
        }

        return Create(candidates[random.Next(candidates.Count)], rarity, itemLevel);
    }

    public ItemDefinition PickDefinition(IReadOnlyList<ItemDefinition> definitions)
    {
        return definitions[random.Next(definitions.Count)];
    }

    private static float WeighSlot(EquipmentSlot slot, LootSpecialty? specialty)
    {
        return specialty is not null && specialty.Slots.Contains(slot) ? specialty.WeightMultiplier : 1f;
    }

    public ItemInstance Create(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        var statRolls = definition.ImplicitStats.Select(range => RollBaseStat(range, rarity, itemLevel)).ToList();
        statRolls.AddRange(RollAffixes(definition, rarity, itemLevel, rarity.AffixCount, NoStats, catalog.SlotAffinities.Guarantees(rarity)));
        var socketCount = random.Next(rarity.MaximumSockets + 1);
        return new ItemInstance(Guid.NewGuid(), definition.Id, rarity.Id, itemLevel, statRolls, socketCount);
    }

    public static ItemInstance CreateUnidentified(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        return new ItemInstance(Guid.NewGuid(), definition.Id, rarity.Id, itemLevel, []);
    }

    public ItemInstance Identify(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        return Create(definition, catalog.GetRarity(item.RarityId), item.ItemLevel) with { Id = item.Id };
    }

    public GemDefinition RollGem()
    {
        var rules = catalog.GemRules;
        var type = rules.Types[random.Next(rules.Types.Count)];
        var qualityIndexes = Enumerable.Range(0, rules.Qualities.Count).ToList();
        var qualityIndex = random.PickWeighted(qualityIndexes, index => rules.Qualities[index].DropWeight);
        return catalog.GetGem(GemDefinition.CreateId(type.Id, qualityIndex));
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
        int affixCount,
        IReadOnlySet<StatType> excludedStats,
        bool guaranteesSignature = false)
    {
        var availableAffixes = ListAvailableAffixes(definition, rarity, itemLevel)
            .Where(affix => !excludedStats.Contains(affix.Range.Stat))
            .ToList();

        var affinity = catalog.SlotAffinities.Get(definition.Slot);
        var needsSignature = guaranteesSignature && !excludedStats.Any(affinity.Includes);
        var focusedAffixCount = definition.Build is null ? 0 : catalog.BuildRules.CountFocusedAffixes(affixCount);
        for (var affixIndex = 0; affixIndex < affixCount && availableAffixes.Count > 0; affixIndex++)
        {
            var isLastChance = needsSignature && affixIndex == affixCount - 1;
            var candidates = isLastChance
                ? PreferAffixes(availableAffixes, affinity.SignatureStats)
                : affixIndex < focusedAffixCount
                    ? PreferAffixes(availableAffixes, definition.Build!.FocusStats)
                    : availableAffixes;
            var selectedAffix = random.PickWeighted(candidates, affix => affix.Weight);
            availableAffixes.RemoveAll(affix => affix.Range.Stat == selectedAffix.Range.Stat);
            needsSignature &= !affinity.Includes(selectedAffix.Range.Stat);
            yield return RollStat(selectedAffix.Range, rarity, itemLevel);
        }
    }

    private static List<AffixDefinition> PreferAffixes(List<AffixDefinition> affixes, IReadOnlyList<StatType> preferredStats)
    {
        var preferredAffixes = affixes.Where(affix => preferredStats.Contains(affix.Range.Stat)).ToList();
        return preferredAffixes.Count > 0 ? preferredAffixes : affixes;
    }

    public List<AffixDefinition> ListAvailableAffixes(ItemDefinition definition, RarityDefinition rarity, int itemLevel)
    {
        return catalog.Affixes
            .Where(affix => affix.CanRollOn(definition) && !definition.HasImplicit(affix.Range.Stat))
            .Where(affix => ReachesMinimumRarity(affix, rarity))
            .Where(affix => itemLevel >= affix.MinimumItemLevel)
            .Where(affix => MatchesFocusElement(affix, definition))
            .Where(affix => SuitsBuild(affix, definition) && SuitsFamily(affix, definition))
            .ToList();
    }

    private static bool MatchesFocusElement(AffixDefinition affix, ItemDefinition definition)
    {
        if (definition.FocusElement is not { } focusElement)
        {
            return true;
        }

        var affixElement = ElementStats.FindElement(affix.Range.Stat);
        return affixElement is null || affixElement == focusElement;
    }

    private bool SuitsBuild(AffixDefinition affix, ItemDefinition definition)
    {
        return definition.Build is not { } build
            || catalog.GetClassOrDefault(build.ClassId).BenefitsFrom(affix.Range.Stat);
    }

    private bool SuitsFamily(AffixDefinition affix, ItemDefinition definition)
    {
        return definition.FamilyId is not { } familyId
            || catalog.ListFamilyClasses(familyId).Any(characterClass => characterClass.BenefitsFrom(affix.Range.Stat));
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
        return CreateRoll(range, rarity, itemLevel, catalog.AffixTiers.RollQuality(itemLevel, rarity.MinimumRoll, random));
    }

    private StatRoll RollBaseStat(StatRange range, RarityDefinition rarity, int itemLevel)
    {
        return CreateRoll(
            range, rarity, itemLevel, rarity.MinimumRoll + (1f - rarity.MinimumRoll) * random.NextSingle());
    }

    private static StatRoll CreateRoll(StatRange range, RarityDefinition rarity, int itemLevel, float rollRatio)
    {
        var rolledValue = range.Minimum + (range.Maximum - range.Minimum) * rollRatio;
        return new StatRoll(range.Stat, StatScaling.Scale(range, rarity, itemLevel, rolledValue));
    }

    private static float CalculateRarityWeight(
        RarityDefinition rarity, int itemLevel, LootQuality quality, float rarityBonus)
    {
        var weight = rarity.CalculateLevelWeight(itemLevel) * (1f + rarityBonus * rarity.AffixCount);
        return quality switch
        {
            LootQuality.Boss => rarity.AffixCount >= MinimumBossAffixCount ? weight : 0f,
            LootQuality.Elite when rarity.AffixCount > 0 => weight * EliteRarityWeightMultiplier,
            _ => weight
        };
    }
}
