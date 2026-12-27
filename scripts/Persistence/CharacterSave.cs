using ArpgBase.Items;
using ArpgBase.Players;

namespace ArpgBase.Persistence;

public sealed record CharacterSave
{
    public const int CurrentSchemaVersion = 6;

    private const int InitialPotionCount = 5;

    public int SchemaVersion { get; init; } = CurrentSchemaVersion;
    public Guid Id { get; init; } = Guid.NewGuid();
    public string Name { get; init; } = "Herói";
    public int Level { get; init; } = 1;
    public float Experience { get; init; }
    public string? HomeTownId { get; init; }
    public string? DifficultyId { get; init; }
    public List<string> ClearedDifficultyIds { get; init; } = [];
    public List<string> UnlockedZoneIds { get; init; } = [];
    public List<string> UnlockedMapMechanicIds { get; init; } = [];
    public int HighestRiftLevel { get; init; }
    public List<string> DefeatedRiftBossIds { get; init; } = [];
    public Contracts.ContractSave? Contracts { get; init; }
    public Dictionary<string, int> QuestProgress { get; init; } = [];
    public List<string> ClaimedQuestIds { get; init; } = [];
    public string? FollowedQuestId { get; init; }
    public List<string> FoundMemoryIds { get; init; } = [];
    public List<string> TormentVictoryIds { get; init; } = [];
    public Dictionary<string, int> TormentKeys { get; init; } = [];
    public Dictionary<string, int> SkillRanks { get; init; } = [];
    public Dictionary<string, int> AugmentRanks { get; init; } = [];
    public List<string?> SkillSlots { get; init; } = [];
    public string? ClassId { get; init; }
    public Dictionary<CharacterAttribute, int> AttributePoints { get; init; } = [];
    public string? SkinId { get; init; }
    public string? AuraId { get; init; }
    public string? CompanionOutfitId { get; init; }
    public string? TitleId { get; init; }
    public List<ItemInstance> Inventory { get; init; } = [];
    public Dictionary<EquipmentSlot, ItemInstance> Equipment { get; init; } = [];
    public Dictionary<EquipmentSlot, ItemInstance> ReserveWeaponSet { get; init; } = [];
    public int ActiveWeaponSet { get; init; }
    public Dictionary<string, int> Essences { get; init; } = [];
    public List<Guid> AppliedStashTransferIds { get; init; } = [];
    public List<Guid> LockedItemIds { get; init; } = [];
    public List<CharacterBuildSave> Builds { get; init; } = [];
    public Dictionary<string, int> Gems { get; init; } = [];
    public Dictionary<string, int> BossFragments { get; init; } = [];
    public List<string> FoundUniqueIds { get; init; } = [];
    public int ActiveBuildIndex { get; init; }
    public List<string?> EffectPotionSlots { get; init; } = [];
    public List<string> OwnedEffectPotionIds { get; init; } = [];
    public Dictionary<string, int> EffectPotionCharges { get; init; } = [];
    public int ParagonLevel { get; init; }
    public float ParagonExperience { get; init; }
    public Dictionary<string, int> ParagonRanks { get; init; } = [];
    public Dictionary<string, int> EnemyKills { get; init; } = [];

    public Dictionary<PotionType, int> Potions { get; init; } = new()
    {
        [PotionType.Health] = InitialPotionCount,
        [PotionType.Mana] = InitialPotionCount
    };
}
