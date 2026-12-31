using ArpgBase.Bestiary;
using ArpgBase.Actions;
using ArpgBase.Combat;
using ArpgBase.Contracts;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Paragon;
using ArpgBase.Persistence;
using ArpgBase.Quests;
using ArpgBase.Rifts;
using ArpgBase.Skills;

namespace ArpgBase.Players;

public sealed class Character
{
    public const int InventoryCapacity = 64;
    public const int MaximumLevel = 100;
    public const int BuildCount = 3;
    public const int MaximumBuildNameLength = 18;

    private const float BaseExperienceToLevel = 95f;
    private const float ExperienceGrowthExponent = 1.6f;

    private readonly List<ItemInstance> _inventory;
    private readonly Dictionary<EquipmentSlot, ItemInstance> _equipment;
    private readonly Dictionary<EquipmentSlot, ItemInstance> _reserveWeapons;
    private readonly Dictionary<PotionType, int> _potions;
    private readonly HashSet<Guid> _lockedItemIds;
    private readonly List<CharacterBuildSave> _builds;
    private readonly HashSet<string> _foundUniqueIds;
    private readonly Dictionary<Element, ElementPalette> _palettes = [];

    private readonly GameCatalog _catalog;

    public Character(CharacterSave storedSave, GameCatalog catalog)
    {
        var save = storedSave with { Level = LimitLevel(storedSave.Level) };
        _catalog = catalog;
        Class = catalog.GetClassOrDefault(save.ClassId);
        Attributes = new AttributeAllocation(Class, save.AttributePoints, save.Level);
        Id = save.Id;
        Name = save.Name;
        Level = save.Level;
        Experience = save.Experience;
        _inventory = [.. save.Inventory];
        _equipment = new Dictionary<EquipmentSlot, ItemInstance>(save.Equipment);
        _reserveWeapons = new Dictionary<EquipmentSlot, ItemInstance>(save.ReserveWeaponSet ?? []);
        ActiveWeaponSet = WeaponSet.Normalize(save.ActiveWeaponSet);
        _potions = new Dictionary<PotionType, int>(save.Potions);
        _lockedItemIds = [.. save.LockedItemIds ?? []];
        _builds = PrepareBuilds(save);
        ActiveBuildIndex = Math.Clamp(save.ActiveBuildIndex, 0, BuildCount - 1);
        World = new WorldProgress(catalog, save);
        World.Changed += NotifyChange;
        Quests = new QuestLog(catalog, World, save.QuestProgress, save.ClaimedQuestIds, save.FollowedQuestId);
        Memories = new MemoryLog(catalog.Memories, save.FoundMemoryIds);
        Memories.Changed += NotifyChange;
        Skills = new CharacterSkills(
            catalog, Class, save, () => Level, ReadSkillHaste, ReadSkillLevelBonus, FindEquipmentEffects, ReadStatBonus,
            World.HasReachedOnAnyDifficulty);
        Skills.Changed += NotifyPowerChange;
        Essences = new CurrencyPouch(save.Essences, essenceId => catalog.FindEssence(essenceId)?.StackLimit);
        Essences.Changed += NotifyChange;
        Gems = new CurrencyPouch(save.Gems ?? [], gemId => catalog.FindGem(gemId) is null ? null : catalog.GemRules.StackLimit);
        Gems.Changed += NotifyChange;
        BossFragments = new CurrencyPouch(save.BossFragments ?? [], FindFragmentLimit);
        BossFragments.Changed += NotifyChange;
        Contracts = new ContractProgress(save.Contracts);
        Contracts.Changed += NotifyChange;
        TormentKeys = new CurrencyPouch(save.TormentKeys ?? [], FindTormentKeyLimit);
        TormentKeys.Changed += NotifyChange;
        _foundUniqueIds = [.. (save.FoundUniqueIds ?? []).Where(uniqueId => catalog.FindItem(uniqueId)?.IsUnique == true)];
        StashTransfers = new StashTransferLedger(save.AppliedStashTransferIds);
        Bestiary = new BestiaryLog(catalog.Bestiary, save.EnemyKills);
        PotionBelt = new PotionBelt(
            catalog.EffectPotions,
            new PotionBeltSave(save.EffectPotionSlots, save.OwnedEffectPotionIds, save.EffectPotionCharges),
            Class);
        PotionBelt.Changed += NotifyChange;
        PotionBelt.EffectsChanged += NotifyPowerChange;
        Paragon = new ParagonProgress(catalog.Paragon, save.ParagonLevel, save.ParagonExperience, save.ParagonRanks ?? []);
        Paragon.Changed += NotifyChange;
        Paragon.LeveledUp += () => ParagonLeveledUp?.Invoke();
        Skins = new Wardrobe<SkinDefinition>(catalog.FindSkins(Class), catalog, World, Paragon, save.SkinId);
        Skins.Changed += ApplySkinChange;
        Auras = new Wardrobe<AuraDefinition>(catalog.Auras, catalog, World, Paragon, save.AuraId);
        Auras.Changed += NotifyChange;
        CompanionOutfits = new Wardrobe<CompanionOutfit>(
            catalog.CompanionOutfits, catalog, World, Paragon, save.CompanionOutfitId);
        CompanionOutfits.Changed += NotifyChange;
        Titles = new Wardrobe<TitleDefinition>(catalog.Titles, catalog, World, Paragon, save.TitleId);
        Titles.Changed += NotifyChange;
        Stats = CalculateStats();
    }

    public event Action? Changed;
    public event Action? LeveledUp;
    public event Action? ParagonLeveledUp;
    public event Action<ItemInstance>? ItemDropped;
    public event Action<ItemInstance>? DropRequested;

    public Guid Id { get; }
    public string Name { get; }
    public int Level { get; private set; }
    public float Experience { get; private set; }
    public WorldProgress World { get; }
    public CharacterStats Stats { get; private set; }
    public CharacterClass Class { get; }
    public AttributeAllocation Attributes { get; }
    public CharacterSkills Skills { get; }
    public SkinDefinition Skin => Skins.Worn;
    public Wardrobe<SkinDefinition> Skins { get; }
    public Wardrobe<AuraDefinition> Auras { get; }
    public Wardrobe<CompanionOutfit> CompanionOutfits { get; }
    public Wardrobe<TitleDefinition> Titles { get; }
    public CurrencyPouch Essences { get; }
    public CurrencyPouch Gems { get; }
    public CurrencyPouch BossFragments { get; }
    public ContractProgress Contracts { get; }
    public QuestLog Quests { get; }
    public MemoryLog Memories { get; }
    public CurrencyPouch TormentKeys { get; }
    public IReadOnlySet<string> FoundUniqueIds => _foundUniqueIds;
    public PotionBelt PotionBelt { get; }
    public ParagonProgress Paragon { get; }
    public bool IsAtMaximumLevel => Level >= MaximumLevel;
    public float ExperienceRatio => IsAtMaximumLevel ? Paragon.ExperienceRatio : Experience / ExperienceToNextLevel;
    public StashTransferLedger StashTransfers { get; }
    public BestiaryLog Bestiary { get; }
    public int AvailableAttributePoints => Attributes.CountAvailablePoints(Level);
    public int EarnedAttributePoints => AttributeAllocation.PointsPerLevel * Level;
    public IReadOnlyList<ItemInstance> Inventory => _inventory;
    public IReadOnlyDictionary<EquipmentSlot, ItemInstance> Equipment => _equipment;
    public IReadOnlyDictionary<EquipmentSlot, ItemInstance> ReserveWeapons => _reserveWeapons;
    public int ActiveWeaponSet { get; private set; }
    public int ActiveBuildIndex { get; private set; }
    public IReadOnlyList<string> BuildNames => _builds.Select(build => build.Name).ToList();
    public int CarriedCurrencyCount => Essences.Counts.Values.Sum() + Gems.Counts.Values.Sum();
    public bool IsInventoryFull => _inventory.Count >= InventoryCapacity;
    public float ExperienceToNextLevel => BaseExperienceToLevel * MathF.Pow(Level, ExperienceGrowthExponent);

    public Element AttackElement => EquippedWeapon?.Element ?? Class.DefaultElement;

    public EquippedSets EquippedSets => new(ListEquippedDefinitions());

    public ItemDefinition? EquippedWeapon => _equipment.TryGetValue(EquipmentSlot.Weapon, out var weapon)
        ? _catalog.GetItem(weapon.DefinitionId)
        : null;

    public ItemDefinition? EquippedShield => _equipment.TryGetValue(EquipmentSlot.Shield, out var shield)
        ? _catalog.GetItem(shield.DefinitionId)
        : null;

    public PlayerLook Look => new(Class, Level, Skin, EquippedWeapon, EquippedShield, Auras.Worn, Titles.Worn);

    public CharacterSave ToSave()
    {
        return new CharacterSave
        {
            Id = Id,
            Name = Name,
            Level = Level,
            Experience = Experience,
            HomeTownId = World.HomeTownId,
            DifficultyId = World.Difficulty.Id,
            ClearedDifficultyIds = [.. World.ClearedDifficultyIds],
            ClassId = Class.Id,
            AttributePoints = new Dictionary<CharacterAttribute, int>(Attributes.InvestedPoints),
            SkillRanks = new Dictionary<string, int>(Skills.Book.Ranks),
            AugmentRanks = new Dictionary<string, int>(Skills.Augments.Ranks),
            SkillSlots = [.. Skills.Loadout.SkillIds],
            SkinId = Skin.Id,
            AuraId = Auras.Worn.Id,
            CompanionOutfitId = CompanionOutfits.Worn.Id,
            TitleId = Titles.Worn.Id,
            UnlockedZoneIds = [.. World.UnlockedZoneKeys],
            UnlockedMapMechanicIds = [.. World.UnlockedMechanicIds],
            HighestRiftLevel = World.HighestRiftLevel,
            DefeatedRiftBossIds = [.. World.DefeatedRiftBossIds],
            Contracts = Contracts.ToSave(),
            QuestProgress = new Dictionary<string, int>(Quests.Progress),
            ClaimedQuestIds = [.. Quests.ClaimedIds],
            FollowedQuestId = Quests.FollowedId,
            FoundMemoryIds = [.. Memories.FoundIds],
            TormentVictoryIds = [.. World.TormentVictoryIds],
            TormentKeys = new Dictionary<string, int>(TormentKeys.Counts),
            Potions = new Dictionary<PotionType, int>(_potions),
            Inventory = [.. _inventory],
            Equipment = new Dictionary<EquipmentSlot, ItemInstance>(_equipment),
            ReserveWeaponSet = new Dictionary<EquipmentSlot, ItemInstance>(_reserveWeapons),
            ActiveWeaponSet = ActiveWeaponSet,
            Essences = new Dictionary<string, int>(Essences.Counts),
            Gems = new Dictionary<string, int>(Gems.Counts),
            BossFragments = new Dictionary<string, int>(BossFragments.Counts),
            FoundUniqueIds = [.. _foundUniqueIds],
            AppliedStashTransferIds = [.. StashTransfers.AppliedTransferIds],
            EnemyKills = new Dictionary<string, int>(Bestiary.Kills),
            LockedItemIds = [.. _lockedItemIds.Where(IsCarried)],
            Builds = ListBuildsWithActiveSnapshot(),
            ActiveBuildIndex = ActiveBuildIndex,
            EffectPotionSlots = [.. PotionBelt.SlotIds],
            OwnedEffectPotionIds = [.. PotionBelt.OwnedEffectIds],
            EffectPotionCharges = new Dictionary<string, int>(PotionBelt.Charges),
            ParagonLevel = Paragon.Level,
            ParagonExperience = Paragon.Experience,
            ParagonRanks = new Dictionary<string, int>(Paragon.Ranks)
        };
    }

    public static int LimitLevel(int level) => Math.Clamp(level, 1, MaximumLevel);

    public void GainExperience(float amount)
    {
        if (IsAtMaximumLevel)
        {
            Paragon.GainExperience(amount);
            return;
        }

        Experience += amount;
        var previousLevel = Level;
        while (Experience >= ExperienceToNextLevel && Level < MaximumLevel)
        {
            Experience -= ExperienceToNextLevel;
            Level++;
        }

        var paragonExperience = IsAtMaximumLevel ? Experience : 0f;
        if (IsAtMaximumLevel)
        {
            Experience = 0f;
        }

        NotifyExperience(previousLevel);

        Paragon.GainExperience(paragonExperience);
    }

    private void NotifyExperience(int previousLevel)
    {
        if (Level == previousLevel)
        {
            NotifyChange();
            return;
        }

        NotifyPowerChange();
        LeveledUp?.Invoke();
    }

    public int CountPotions(PotionType type) => _potions.GetValueOrDefault(type);

    public int GetPotionCapacity(PotionDefinition potion)
    {
        return potion.Capacity + (int)MathF.Round(Stats.GetBonus(potion.CapacityStat));
    }

    public float GetPotionRestoration(PotionDefinition potion, float maximumResource)
    {
        return maximumResource * potion.RestoredFraction * (1f + Stats.GetBonus(potion.RestorationStat));
    }

    public bool IsPotionPouchFull(PotionDefinition potion) => CountPotions(potion.Type) >= GetPotionCapacity(potion);

    public bool TryAddPotion(PotionDefinition potion)
    {
        if (IsPotionPouchFull(potion))
        {
            return false;
        }

        _potions[potion.Type] = CountPotions(potion.Type) + 1;
        NotifyChange();
        return true;
    }

    public bool TryConsumePotion(PotionType type)
    {
        if (CountPotions(type) == 0)
        {
            return false;
        }

        _potions[type]--;
        NotifyChange();
        return true;
    }

    public void RefillPotion(PotionDefinition potion)
    {
        if (CountPotions(potion.Type) >= potion.TownRefill)
        {
            return;
        }

        _potions[potion.Type] = potion.TownRefill;
        NotifyChange();
    }

    public bool TryCollect(ItemInstance item)
    {
        if (IsInventoryFull)
        {
            return false;
        }

        _inventory.Add(item);
        RememberUnique(item);
        NotifyChange();
        return true;
    }

    public IEnumerable<UniqueEffect> FindEquipmentEffects(SkillDefinition skill)
    {
        return ListEquippedDefinitions()
            .SelectMany(definition => definition.Unique?.Effects ?? [])
            .Concat(EquippedSets.ListSkillEffects())
            .Where(effect => effect.SkillId == skill.Id);
    }

    public IEnumerable<UniquePower> ListEquippedPowers()
    {
        return ListEquippedDefinitions().SelectMany(definition => definition.Unique?.GrantedPowers ?? []);
    }

    private IEnumerable<ItemDefinition> ListEquippedDefinitions()
    {
        return _equipment.Values.Select(item => _catalog.GetItem(item.DefinitionId));
    }

    private void RememberUnique(ItemInstance item)
    {
        if (_catalog.GetItem(item.DefinitionId).IsUnique)
        {
            _foundUniqueIds.Add(item.DefinitionId);
        }
    }

    private int? FindTormentKeyLimit(string keyId)
    {
        return _catalog.RiftBosses.Any(boss => TormentRules.FindKeyId(boss.Id) == keyId) ? 999 : null;
    }

    private int? FindFragmentLimit(string fragmentId)
    {
        var isKnownBoss = _catalog.UniqueRules.Items
            .Any(unique => UniqueRules.CreateFragmentId(unique.BossEnemyId) == fragmentId);
        return isKnownBoss ? 9999 : null;
    }

    public bool IsLocked(ItemInstance item) => _lockedItemIds.Contains(item.Id);

    public void ToggleLock(ItemInstance item)
    {
        if (!_inventory.Contains(item))
        {
            return;
        }

        if (!_lockedItemIds.Remove(item.Id))
        {
            _lockedItemIds.Add(item.Id);
        }

        NotifyChange();
    }

    public bool CanUse(ItemInstance item) => CanUse(_catalog.GetItem(item.DefinitionId));

    public bool Suits(ItemDefinition definition)
    {
        return CanUse(definition) && (definition.FamilyId is null || definition.FamilyId == Class.FamilyId);
    }

    public bool CanUse(ItemDefinition definition)
    {
        return _catalog.IsSameFamily(definition.ClassId, Class);
    }

    public bool TryEquip(ItemInstance item)
    {
        if (item.IsUnidentified || !CanUse(item))
        {
            return false;
        }

        var definition = _catalog.GetItem(item.DefinitionId);
        var replacedSlots = FindReplacedSlots(definition).Where(_equipment.ContainsKey).ToList();
        var inventoryIndex = _inventory.IndexOf(item);
        var hasRoomForReplacedItems = _inventory.Count - 1 + replacedSlots.Count <= InventoryCapacity;
        if (inventoryIndex < 0 || !hasRoomForReplacedItems)
        {
            return false;
        }

        _inventory.RemoveAt(inventoryIndex);
        foreach (var replacedSlot in replacedSlots)
        {
            _equipment.Remove(replacedSlot, out var replacedItem);
            _inventory.Insert(inventoryIndex, replacedItem!);
        }

        _equipment[definition.Slot] = item;
        NotifyPowerChange();
        return true;
    }

    public IReadOnlyList<ItemInstance> FindReplacedItems(ItemInstance item)
    {
        return FindReplacedSlots(_catalog.GetItem(item.DefinitionId))
            .Where(_equipment.ContainsKey)
            .Select(slot => _equipment[slot])
            .ToList();
    }

    public bool CanExchange(IReadOnlyCollection<ItemInstance> consumedItems, int receivedCount)
    {
        return consumedItems.All(_inventory.Contains)
            && _inventory.Count - consumedItems.Count + receivedCount <= InventoryCapacity;
    }

    public void ReceiveTradedItems(IReadOnlyCollection<ItemInstance> items)
    {
        _inventory.AddRange(items);
        NotifyChange();
    }

    public bool TryExchange(
        IReadOnlyCollection<ItemInstance> consumedItems,
        IReadOnlyCollection<ItemInstance> receivedItems)
    {
        if (!CanExchange(consumedItems, receivedItems.Count))
        {
            return false;
        }

        _inventory.RemoveAll(consumedItems.Contains);
        _inventory.AddRange(receivedItems);
        NotifyChange();
        return true;
    }

    public void SortInventory()
    {
        var sortedItems = ItemSorting.Sort(_inventory, _catalog);
        _inventory.Clear();
        _inventory.AddRange(sortedItems);
        NotifyChange();
    }

    public void InvestAttribute(CharacterAttribute attribute, int points)
    {
        if (!Attributes.TryInvest(attribute, points, Level))
        {
            return;
        }

        NotifyPowerChange();
    }

    public void ResetAttributes()
    {
        Attributes.Reset();
        NotifyPowerChange();
    }

    public ElementPalette GetPalette(Element element)
    {
        if (_palettes.TryGetValue(element, out var knownPalette))
        {
            return knownPalette;
        }

        var colors = Skin.ElementColors.GetValueOrDefault(element) ?? _catalog.GetElement(element).Colors;
        return _palettes[element] = ElementPalette.Create(colors);
    }

    private void ApplySkinChange()
    {
        _palettes.Clear();
        NotifyChange();
    }

    public void SwitchBuild(int buildIndex)
    {
        if (buildIndex == ActiveBuildIndex || buildIndex < 0 || buildIndex >= BuildCount)
        {
            return;
        }

        _builds[ActiveBuildIndex] = SnapshotActiveBuild();
        ActiveBuildIndex = buildIndex;
        var build = _builds[buildIndex];
        Attributes.Load(build.AttributePoints, Level);
        Skills.Load(build, Level);
        NotifyPowerChange();
    }

    public void CopyActiveBuild(int targetIndex)
    {
        if (targetIndex == ActiveBuildIndex || targetIndex < 0 || targetIndex >= BuildCount)
        {
            return;
        }

        _builds[targetIndex] = SnapshotActiveBuild() with { Name = _builds[targetIndex].Name };
        NotifyChange();
    }

    public void RenameActiveBuild(string name)
    {
        var trimmedName = name.Trim();
        if (trimmedName.Length == 0)
        {
            return;
        }

        var shortenedName = trimmedName[..Math.Min(trimmedName.Length, MaximumBuildNameLength)];
        _builds[ActiveBuildIndex] = _builds[ActiveBuildIndex] with { Name = shortenedName };
        NotifyChange();
    }

    public void SwapWeaponSets()
    {
        foreach (var slot in WeaponSet.Slots)
        {
            var hasActiveItem = _equipment.Remove(slot, out var activeItem);
            if (_reserveWeapons.Remove(slot, out var reserveItem))
            {
                _equipment[slot] = reserveItem;
            }

            if (hasActiveItem)
            {
                _reserveWeapons[slot] = activeItem!;
            }
        }

        ActiveWeaponSet = WeaponSet.Other(ActiveWeaponSet);
        NotifyPowerChange();
    }

    public void Unequip(EquipmentSlot slot)
    {
        if (IsInventoryFull || !_equipment.Remove(slot, out var removedItem))
        {
            return;
        }

        _inventory.Add(removedItem);
        NotifyPowerChange();
    }

    public void RequestDrop(ItemInstance item)
    {
        if (!_inventory.Contains(item) || IsLocked(item))
        {
            return;
        }

        DropRequested?.Invoke(item);
    }

    public void Drop(ItemInstance item)
    {
        if (!_inventory.Remove(item))
        {
            return;
        }

        NotifyChange();
        ItemDropped?.Invoke(item);
    }

    public bool Carries(Guid itemId)
    {
        return IsCarried(itemId) || _reserveWeapons.Values.Any(item => item.Id == itemId);
    }

    public void ApplyChange(AccountChange change)
    {
        _inventory.RemoveAll(item => change.RemovedItemIds.Contains(item.Id));
        RemoveEquipped(_equipment, change.RemovedItemIds);
        RemoveEquipped(_reserveWeapons, change.RemovedItemIds);
        change.ChangedItems.ForEach(ReplaceCarried);
        _inventory.AddRange(change.AddedItems);
        change.AddedItems.ForEach(RememberUnique);
        Essences.ApplyChange(change.Essences);
        Gems.ApplyChange(change.Gems);
        BossFragments.ApplyChange(change.BossFragments);
        TormentKeys.ApplyChange(change.TormentKeys);
        Quests.MarkClaimed(change.ClaimedQuestIds);
        foreach (var (potionType, amount) in change.Potions)
        {
            _potions[potionType] = Math.Max(0, CountPotions(potionType) + amount);
        }

        foreach (var potion in change.EffectPotionIds.Select(_catalog.EffectPotions.Find).OfType<EffectPotionDefinition>())
        {
            PotionBelt.Unlock(potion);
        }

        SynchronizeExperience(change);
    }

    private void SynchronizeExperience(AccountChange change)
    {
        var hasLeveledUp = change.Level > Level;
        Level = LimitLevel(change.Level);
        Experience = change.Experience;
        NotifyPowerChange();
        if (hasLeveledUp)
        {
            LeveledUp?.Invoke();
        }

        Paragon.Synchronize(change.ParagonLevel, change.ParagonExperience);
    }

    public void RevealCarried(ItemInstance identifiedItem)
    {
        ReplaceCarried(identifiedItem);
        NotifyChange();
    }

    private void ReplaceCarried(ItemInstance changedItem)
    {
        var inventoryIndex = _inventory.FindIndex(item => item.Id == changedItem.Id);
        if (inventoryIndex >= 0)
        {
            _inventory[inventoryIndex] = changedItem;
            return;
        }

        ReplaceEquipped(_equipment, changedItem);
        ReplaceEquipped(_reserveWeapons, changedItem);
    }

    private static void ReplaceEquipped(Dictionary<EquipmentSlot, ItemInstance> equipment, ItemInstance changedItem)
    {
        foreach (var slot in equipment.Keys.Where(slot => equipment[slot].Id == changedItem.Id).ToList())
        {
            equipment[slot] = changedItem;
        }
    }

    private static void RemoveEquipped(Dictionary<EquipmentSlot, ItemInstance> equipment, IReadOnlyCollection<Guid> itemIds)
    {
        foreach (var slot in equipment.Keys.Where(slot => itemIds.Contains(equipment[slot].Id)).ToList())
        {
            equipment.Remove(slot);
        }
    }

    public bool TryApplyEssence(ItemInstance originalItem, ItemInstance modifiedItem, string essenceId)
    {
        var inventoryIndex = _inventory.IndexOf(originalItem);
        if (inventoryIndex < 0 || !Essences.TryRemove(essenceId, 1))
        {
            return false;
        }

        _inventory[inventoryIndex] = modifiedItem;
        NotifyChange();
        return true;
    }

    public bool TrySocketGem(ItemInstance originalItem, ItemInstance socketedItem, string gemId)
    {
        var inventoryIndex = _inventory.IndexOf(originalItem);
        if (inventoryIndex < 0 || !Gems.TryRemove(gemId, 1))
        {
            return false;
        }

        _inventory[inventoryIndex] = socketedItem;
        NotifyChange();
        return true;
    }

    public bool TryUnsocketGems(ItemInstance originalItem, ItemInstance emptiedItem)
    {
        var inventoryIndex = _inventory.IndexOf(originalItem);
        var gemCounts = originalItem.SocketedGems.GroupBy(gem => gem.GemId).ToList();
        if (inventoryIndex < 0 || gemCounts.Any(group => Gems.CountRoom(group.Key) < group.Count()))
        {
            return false;
        }

        gemCounts.ForEach(group => Gems.TryAdd(group.Key, group.Count()));
        _inventory[inventoryIndex] = emptiedItem;
        NotifyChange();
        return true;
    }

    public int ReturnGems(IEnumerable<ItemInstance> consumedItems)
    {
        return consumedItems
            .SelectMany(item => item.SocketedGems)
            .Count(gem => Gems.TryAdd(gem.GemId, 1));
    }

    public bool TryUpgradeGem(string gemId, string upgradedGemId, int requiredCount)
    {
        if (Gems.Count(gemId) < requiredCount || Gems.CountRoom(upgradedGemId) < 1)
        {
            return false;
        }

        Gems.TryRemove(gemId, requiredCount);
        Gems.TryAdd(upgradedGemId, 1);
        return true;
    }

    public CurrencyPouch FindCurrencyPouch(string currencyId) => Gems.Accepts(currencyId) ? Gems : Essences;

    public int CountCurrencyRoom(string currencyId) => FindCurrencyPouch(currencyId).CountRoom(currencyId);

    public bool TryCollectCurrency(string currencyId)
    {
        return CountCurrencyRoom(currencyId) > 0 && FindCurrencyPouch(currencyId).TryAdd(currencyId, 1);
    }

    public bool TryApplyStashTransfer(CurrencyTransfer transfer)
    {
        if (StashTransfers.HasApplied(transfer.Id))
        {
            return true;
        }

        var pouch = FindCurrencyPouch(transfer.EssenceId);
        var isApplied = transfer.CharacterChange >= 0
            ? pouch.TryAdd(transfer.EssenceId, transfer.CharacterChange)
            : pouch.TryRemove(transfer.EssenceId, -transfer.CharacterChange);
        if (!isApplied)
        {
            return false;
        }

        StashTransfers.Record(transfer.Id);
        NotifyChange();
        return true;
    }

    public void Discard(ItemInstance item)
    {
        if (!_inventory.Remove(item))
        {
            return;
        }

        NotifyChange();
    }

    private IEnumerable<EquipmentSlot> FindReplacedSlots(ItemDefinition definition)
    {
        yield return definition.Slot;
        if (definition is { Slot: EquipmentSlot.Weapon, IsTwoHanded: true })
        {
            yield return EquipmentSlot.Shield;
        }

        if (definition.Slot == EquipmentSlot.Shield && EquippedWeapon is { IsTwoHanded: true })
        {
            yield return EquipmentSlot.Weapon;
        }
    }

    private static List<CharacterBuildSave> PrepareBuilds(CharacterSave save)
    {
        var builds = (save.Builds ?? []).Take(BuildCount).ToList();
        if (builds.Count == 0)
        {
            builds.Add(new CharacterBuildSave
            {
                SkillRanks = new Dictionary<string, int>(save.SkillRanks),
                AugmentRanks = new Dictionary<string, int>(save.AugmentRanks),
                AttributePoints = new Dictionary<CharacterAttribute, int>(save.AttributePoints),
                SkillSlots = [.. save.SkillSlots]
            });
        }

        while (builds.Count < BuildCount)
        {
            builds.Add(new CharacterBuildSave());
        }

        return builds.Select((build, buildIndex) => NameBuild(build, buildIndex)).ToList();
    }

    private static CharacterBuildSave NameBuild(CharacterBuildSave build, int buildIndex)
    {
        return string.IsNullOrWhiteSpace(build.Name) || build.Name == "Build"
            ? build with { Name = $"Build {buildIndex + 1}" }
            : build;
    }

    private CharacterBuildSave SnapshotActiveBuild()
    {
        return _builds[ActiveBuildIndex] with
        {
            SkillRanks = new Dictionary<string, int>(Skills.Book.Ranks),
            AugmentRanks = new Dictionary<string, int>(Skills.Augments.Ranks),
            AttributePoints = new Dictionary<CharacterAttribute, int>(Attributes.InvestedPoints),
            SkillSlots = [.. Skills.Loadout.SkillIds]
        };
    }

    private List<CharacterBuildSave> ListBuildsWithActiveSnapshot()
    {
        var builds = _builds.ToList();
        builds[ActiveBuildIndex] = SnapshotActiveBuild();
        return builds;
    }

    private bool IsCarried(Guid itemId)
    {
        return _inventory.Any(item => item.Id == itemId) || _equipment.Values.Any(item => item.Id == itemId);
    }

    private SkillHaste ReadSkillHaste() => Stats.SkillHaste;

    private int ReadSkillLevelBonus(Element element) => Stats.GetSkillLevelBonus(element);

    private float ReadStatBonus(StatType stat) => Stats.GetBonus(stat);

    private CharacterStats CalculateStats()
    {
        return new CharacterStats(
            Class,
            Level,
            _equipment.Values.SelectMany(item => item.AllStats).Concat(EquippedSets.ListStats()),
            Skills.Book,
            Attributes,
            _catalog.Attributes,
            PotionBelt.ActiveBonuses,
            _catalog.StatLimits);
    }

    private void NotifyPowerChange()
    {
        Stats = CalculateStats();
        Skills.ForgetProfiles();
        NotifyChange();
    }

    private void NotifyChange()
    {
        Changed?.Invoke();
    }
}
