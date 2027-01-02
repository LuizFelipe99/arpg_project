using System.Text.Json;
using System.Text.Json.Serialization;
using ArpgBase.Audio;
using ArpgBase.Combat;
using ArpgBase.Enemies;
using ArpgBase.Items;
using ArpgBase.Rifts;
using ArpgBase.Online;
using ArpgBase.Paragon;
using ArpgBase.Players;
using ArpgBase.Players.Motions;
using ArpgBase.Players.Styles;
using ArpgBase.Skills;
using ArpgBase.Visuals;
using ArpgBase.World;

namespace ArpgBase.Core;

public sealed class GameCatalog
{
    private const string UniqueRarityId = "unique";
    private const string HeroicRarityId = "heroic";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        Converters = { new JsonStringEnumConverter() }
    };

    private readonly Dictionary<string, EnemyDefinition> _enemiesById =
        LoadTable<EnemyDefinition>("enemies").ToDictionary(enemy => enemy.Id);

    private readonly Dictionary<string, EssenceDefinition> _essencesById;
    private readonly Dictionary<string, GemDefinition> _gemsById;
    private readonly Dictionary<string, ItemDefinition> _itemsById;
    private readonly Dictionary<string, RarityDefinition> _raritiesById;
    private readonly Dictionary<string, SkillDefinition> _skillsById;
    private readonly Dictionary<string, ZoneDefinition> _zonesById;

    public GameCatalog()
    {
        _essencesById = Essences.ToDictionary(essence => essence.Id);
        ReportSkillTagProblems();
        Gems = GemRules.Types
            .SelectMany(type => GemRules.Qualities.Select((quality, qualityIndex) =>
                new GemDefinition(type, qualityIndex, quality, GemRules.Qualities.Count - 1)))
            .ToList();
        _gemsById = Gems.ToDictionary(gem => gem.Id);
        var baseItems = LoadTable<ItemDefinition>("items");
        var baseItemsById = baseItems.ToDictionary(item => item.Id);
        var uniqueItems = UniqueRules.Items.Select(unique => baseItemsById[unique.BaseItemId] with
        {
            Id = unique.Id,
            Name = unique.Name,
            ClassId = unique.ClassId,
            AffixClassId = GetClassOrDefault(unique.ClassId).LootClassId,
            FamilyId = null,
            Unique = unique
        });
        var buildItems = BuildRules.Builds.SelectMany(build => build.BaseItemIds.Select(baseItemId =>
            build.CreateItem(baseItemsById[baseItemId], GetClassOrDefault(build.ClassId).LootClassId)));
        Items = [.. baseItems, .. uniqueItems, .. buildItems];
        BuildItems = Items.Where(item => item.Build is not null).ToList();
        _itemsById = Items.ToDictionary(item => item.Id);
        _raritiesById = Rarities.ToDictionary(rarity => rarity.Id);
        _skillsById = Skills.ToDictionary(skill => skill.Id);
        _zonesById = Zones.ToDictionary(zone => zone.Id);
    }

    public ExperienceGapRules ExperienceGap { get; } = Load<ExperienceGapRules>("experience_gap");
    public EconomyDefinition Economy { get; } = Load<EconomyDefinition>("economy");
    public IReadOnlyList<WeatherDefinition> Weathers { get; } = LoadTable<WeatherDefinition>("weathers");
    public GroupDefinition Group { get; } = Load<GroupDefinition>("group");
    public CompanionDefinition Companion { get; } = Load<CompanionDefinition>("companion");
    public Bestiary.BestiaryRules Bestiary { get; } = Load<Bestiary.BestiaryRules>("bestiary");
    public StashRules Stash { get; } = Load<StashRules>("stash");
    public MarketRules Market { get; } = Load<MarketRules>("market");
    public StatLimits StatLimits { get; } = Load<StatLimits>("stat_limits");
    public TownPortalRules TownPortal { get; } = Load<TownPortalRules>("town_portal");
    public SpellBrightnessRules SpellBrightness { get; } = Load<SpellBrightnessRules>("spell_brightness");
    public VisualRules Visuals { get; } = Load<VisualRules>("visuals");
    public MapMechanicRules MapMechanics { get; } = Load<MapMechanicRules>("map_mechanics");
    public EffectPotionRules EffectPotions { get; } = Load<EffectPotionRules>("effect_potions");
    public IReadOnlyList<ItemPowerDefinition> ItemPowers { get; } = LoadTable<ItemPowerDefinition>("item_powers");
    public UniqueRules UniqueRules { get; } = Load<UniqueRules>("uniques");
    public SlotAffinityRules SlotAffinities { get; } = Load<SlotAffinityRules>("slot_affinities");
    public BuildRules BuildRules { get; } = Load<BuildRules>("builds");
    public RiftRules Rifts { get; } = Load<RiftRules>("rifts");
    public Contracts.ContractRules Contracts { get; } = Load<Contracts.ContractRules>("contracts");
    public Quests.QuestRules Quests { get; } = Load<Quests.QuestRules>("quests");
    public Quests.VillagerRules Villagers { get; } = Load<Quests.VillagerRules>("villagers");
    public IReadOnlyList<Quests.MemoryDefinition> Memories { get; } = LoadTable<Quests.MemoryDefinition>("memories");
    public Rifts.TormentRules Torment { get; } = Load<Rifts.TormentRules>("torment");
    public IReadOnlyList<Rifts.RiftBossDefinition> RiftBosses { get; } =
        LoadTable<Rifts.RiftBossDefinition>("rift_bosses").OrderBy(boss => boss.UnlockRiftLevel).ToList();
    public ParagonRules Paragon { get; } = Load<ParagonRules>("paragon");
    public AudioRules Audio { get; } = Load<AudioRules>("audio");
    public HeroGripRules HeroGrips { get; } = Load<HeroGripRules>("weapon_grips");
    public IReadOnlyList<HeroRig> HeroRigs { get; } = LoadTable<HeroRig>("skin_rigs");
    public HeroMotionRules HeroMotions { get; } = Load<HeroMotionRules>("hero_motions");
    public IReadOnlyList<ItemDefinition> Items { get; }
    public IReadOnlyList<ItemDefinition> BuildItems { get; }
    public IReadOnlyList<RarityDefinition> Rarities { get; } = LoadTable<RarityDefinition>("rarities");
    public IReadOnlyList<AffixDefinition> Affixes { get; } = LoadTable<AffixDefinition>("affixes");
    public IReadOnlyList<PotionDefinition> Potions { get; } = LoadTable<PotionDefinition>("potions");
    public IReadOnlyList<EssenceDefinition> Essences { get; } = LoadTable<EssenceDefinition>("essences");
    public GemRules GemRules { get; } = Load<GemRules>("gems");
    public IReadOnlyList<GemDefinition> Gems { get; }
    public IReadOnlyList<StashCurrencySlot> StashCurrencySlots { get; } =
        LoadTable<StashCurrencySlot>("stash_currencies");
    public IReadOnlyList<StashCurrencyGroup> StashCurrencyGroups { get; } =
        LoadTable<StashCurrencyGroup>("stash_currency_groups");
    public IReadOnlyList<SkillDefinition> Skills { get; } = LoadTable<SkillDefinition>("skills");
    public AffixTierTable AffixTiers { get; } = new(LoadTable<AffixTier>("affix_tiers"));
    public IEnumerable<CharacterClass> ListFamilyClasses(string familyId)
    {
        return Classes.Where(characterClass => characterClass.FamilyId == familyId);
    }

    public IReadOnlyList<MinionDefinition> Minions { get; } = LoadTable<MinionDefinition>("minions");
    public IReadOnlyList<ElementDefinition> Elements { get; } = LoadTable<ElementDefinition>("elements");
    public IReadOnlyList<PassiveDefinition> Passives { get; } = LoadTable<PassiveDefinition>("passives");
    public IReadOnlyList<SkillTreeDefinition> SkillTrees { get; } = LoadTable<SkillTreeDefinition>("skill_trees");
    public IReadOnlyList<AugmentDefinition> Augments { get; } = LoadTable<AugmentDefinition>("augments");
    public IReadOnlyList<AugmentTier> AugmentTiers { get; } = LoadTable<AugmentTier>("augment_tiers");
    public IReadOnlyList<AuraDefinition> Auras { get; } = LoadTable<AuraDefinition>("auras");
    public IReadOnlyList<CompanionOutfit> CompanionOutfits { get; } = LoadTable<CompanionOutfit>("companion_outfits");
    public IReadOnlyList<TitleDefinition> Titles { get; } = LoadTable<TitleDefinition>("titles");
    public IReadOnlyList<SkinDefinition> Skins { get; } = LoadTable<SkinDefinition>("skins");
    public IReadOnlyList<AttributeDefinition> Attributes { get; } = LoadTable<AttributeDefinition>("attributes");
    public IReadOnlyList<CharacterClass> Classes { get; } = LoadTable<CharacterClass>("classes");
    public IReadOnlyList<CombatStyleDefinition> CombatStyles { get; } =
        LoadTable<CombatStyleDefinition>("combat_styles");
    public IReadOnlyList<ClassFamily> ClassFamilies { get; } = LoadTable<ClassFamily>("class_families");
    public IReadOnlyList<TreeUnlockRule> TreeUnlockRules { get; } = LoadTable<TreeUnlockRule>("tree_unlocks");
    public IReadOnlyList<SkillTagBalance> SkillTagBalances { get; } = LoadTable<SkillTagBalance>("skill_tag_balance");
    public IReadOnlyList<BossDefinition> Bosses { get; } = LoadTable<BossDefinition>("bosses");
    public Interface.PlayerFrameLayout PlayerFrame { get; } = Load<Interface.PlayerFrameLayout>("hud_frame");
    public Interface.PlayerFrameLayout GroupMemberFrame { get; } = Load<Interface.PlayerFrameLayout>("hud_group_frame");
    public IReadOnlyList<DifficultyDefinition> Difficulties { get; } =
        LoadTable<DifficultyDefinition>("difficulties");

    public ZoneDefinition FinalLair => Zones.Last(zone => zone.Kind == ZoneKind.Boss);
    public IReadOnlyList<SceneryDefinition> Sceneries { get; } = LoadTable<SceneryDefinition>("sceneries");
    public IReadOnlyList<TerrainDefinition> Terrains { get; } = LoadTable<TerrainDefinition>("terrains");
    public IReadOnlyList<ZoneDefinition> Zones { get; } = LoadTable<ZoneDefinition>("zones");

    public TerrainDefinition GetTerrain(string terrainId) => Terrains.Single(terrain => terrain.Id == terrainId);

    public SceneryDefinition? FindScenery(ZoneDefinition zone)
    {
        return Sceneries.SingleOrDefault(scenery => scenery.Id == zone.SceneryId);
    }

    public EnemyDefinition GetEnemy(string enemyId) => _enemiesById[enemyId];

    public EnemyDefinition? FindEnemy(string enemyId) => _enemiesById.GetValueOrDefault(enemyId);

    public PotionDefinition GetPotion(PotionType type) => Potions.Single(potion => potion.Type == type);

    public ElementDefinition GetElement(Element element) => Elements.Single(entry => entry.Element == element);

    public CombatStyleDefinition GetCombatStyle(CharacterClass characterClass) =>
        CombatStyles.Single(style => style.ClassId == characterClass.Id);

    public SkillDefinition GetSkill(string skillId) => _skillsById[skillId];

    public SkillDefinition? FindSkill(string nodeId) => _skillsById.GetValueOrDefault(nodeId);

    public PassiveDefinition GetPassive(string passiveId) => Passives.Single(passive => passive.Id == passiveId);

    private void ReportSkillTagProblems()
    {
        foreach (var problem in Skills.SelectMany(SkillTagRules.FindProblems))
        {
            GameLog.ReportError($"Tags de magia em skills.json: {problem}");
        }
    }

    public AuraDefinition GetAuraOrDefault(string? auraId)
    {
        return Auras.FirstOrDefault(aura => aura.Id == auraId) ?? Auras[0];
    }

    public TitleDefinition GetTitleOrDefault(string? titleId)
    {
        return Titles.FirstOrDefault(title => title.Id == titleId) ?? Titles[0];
    }

    public SkinDefinition GetSkinOrDefault(string? skinId, CharacterClass characterClass)
    {
        var skins = FindSkins(characterClass);
        return skins.Find(skin => skin.Id == skinId) ?? skins[0];
    }

    public List<SkinDefinition> FindSkins(CharacterClass characterClass)
    {
        return Skins
            .Where(skin => IsSameFamily(skin.ClassId, characterClass))
            .OrderByDescending(skin => skin.Id == characterClass.TitleSkinId)
            .ThenByDescending(skin => skin.ClassId == characterClass.Id)
            .ToList();
    }

    public ClassFamily GetFamily(CharacterClass characterClass)
    {
        return ClassFamilies.Single(family => family.Id == characterClass.FamilyId);
    }

    public bool IsSameFamily(string? classId, CharacterClass characterClass)
    {
        return classId is null || GetClassOrDefault(classId).FamilyId == characterClass.FamilyId;
    }

    public IReadOnlyList<SkillTreeDefinition> FindTrees(CharacterClass characterClass)
    {
        return SkillTrees
            .Where(tree => IsSameFamily(tree.ClassId, characterClass))
            .OrderBy(tree => tree.ClassId != characterClass.Id)
            .ToList();
    }

    public CharacterClass GetClassOrDefault(string? classId)
    {
        return Classes.FirstOrDefault(characterClass => characterClass.Id == classId) ?? Classes[0];
    }

    public BossDefinition GetBoss(string enemyId) => Bosses.Single(boss => boss.EnemyId == enemyId);

    public Rifts.RiftBossDefinition? FindRiftBoss(string id) => RiftBosses.FirstOrDefault(boss => boss.Id == id);

    public Rifts.RiftBossDefinition? FindRiftBossAtLevel(int riftLevel) =>
        RiftBosses.FirstOrDefault(boss => boss.UnlockRiftLevel == riftLevel);

    public DifficultyDefinition GetDifficultyOrDefault(string? difficultyId)
    {
        return Difficulties.FirstOrDefault(difficulty => difficulty.Id == difficultyId) ?? Difficulties[0];
    }

    public ZoneDefinition GetTownOfAct(int act) => Zones.First(zone => zone.IsTown && zone.Act == act);

    public ZoneDefinition GetZone(string zoneId) => _zonesById[zoneId];

    public ZoneDefinition? FindZone(string zoneId) => _zonesById.GetValueOrDefault(zoneId);

    public ZoneDefinition GetTownOrDefault(string? zoneId)
    {
        var requestedZone = zoneId is null ? null : _zonesById.GetValueOrDefault(zoneId);
        return requestedZone is { IsTown: true } ? requestedZone : Zones.First(zone => zone.IsTown);
    }

    public ItemDefinition GetItem(string itemId) => _itemsById[itemId];

    public ItemDefinition? FindItem(string itemId) => _itemsById.GetValueOrDefault(itemId);

    public RarityDefinition UniqueRarity => GetRarity(UniqueRarityId);

    public RarityDefinition HeroicRarity => GetRarity(HeroicRarityId);

    public ItemPowerDefinition GetItemPower(ItemPowerKind kind) => ItemPowers.Single(power => power.Kind == kind);

    public IReadOnlyList<ItemDefinition> FindBossUniques(string bossEnemyId)
    {
        return Items.Where(item => item.Unique is { IsHeroic: false } unique && unique.BossEnemyId == bossEnemyId).ToList();
    }

    public IReadOnlyList<ItemDefinition> FindBossHeroics(string bossEnemyId)
    {
        return Items.Where(item => item.Unique is { IsHeroic: true } heroic && heroic.BossEnemyId == bossEnemyId).ToList();
    }

    public IReadOnlyList<ItemDefinition> FindBossBuildItems(string bossEnemyId)
    {
        return BuildRules.FindBossDrop(bossEnemyId) is { } drop
            ? BuildItems.Where(item => drop.BuildIds.Contains(item.Build!.Id)).ToList()
            : [];
    }

    public IReadOnlyList<BuildDefinition> FindBossBuilds(string bossEnemyId)
    {
        return BuildRules.FindBossDrop(bossEnemyId) is { } drop
            ? BuildRules.Builds.Where(build => drop.BuildIds.Contains(build.Id)).ToList()
            : [];
    }

    public EssenceDefinition GetEssence(string essenceId) => _essencesById[essenceId];

    public EssenceDefinition? FindEssence(string essenceId) => _essencesById.GetValueOrDefault(essenceId);

    public GemDefinition? FindGem(string gemId) => _gemsById.GetValueOrDefault(gemId);

    public GemDefinition GetGem(string gemId) => _gemsById[gemId];

    public int? FindCurrencyStackLimit(string currencyId)
    {
        if (FindEssence(currencyId) is { } essence)
        {
            return essence.StackLimit;
        }

        return FindGem(currencyId) is not null ? GemRules.StackLimit : null;
    }

    public ItemDefinition? FindWeapon(string itemId, CharacterClass characterClass)
    {
        return _itemsById.GetValueOrDefault(itemId) is { Slot: EquipmentSlot.Weapon } weapon
            && IsSameFamily(weapon.ClassId, characterClass)
                ? weapon
                : null;
    }

    public ItemDefinition? FindShield(string itemId)
    {
        return _itemsById.GetValueOrDefault(itemId) is { Slot: EquipmentSlot.Shield } shield ? shield : null;
    }

    public HeroRig? FindHeroRig(string skinId) => HeroRigs.FirstOrDefault(rig => rig.SkinId == skinId);

    public RarityDefinition GetRarity(string rarityId) => _raritiesById[rarityId];

    public bool Recognizes(ItemInstance item)
    {
        return _itemsById.ContainsKey(item.DefinitionId) && _raritiesById.ContainsKey(item.RarityId);
    }

    public static List<TDefinition> LoadTable<TDefinition>(string tableName)
    {
        return Load<List<TDefinition>>(tableName);
    }

    private static TContent Load<TContent>(string tableName)
    {
        var tableContent = GameTables.ReadText(tableName);
        if (string.IsNullOrEmpty(tableContent))
        {
            throw new InvalidOperationException($"Tabela vazia ou ausente: {tableName}");
        }

        return JsonSerializer.Deserialize<TContent>(TableLocalizer.Translate(tableContent), SerializerOptions)
            ?? throw new InvalidOperationException($"Tabela inválida: {tableName}");
    }
}
