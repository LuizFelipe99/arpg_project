using System.Text.Json.Serialization;
using ArpgBase.Items;
using ArpgBase.Rifts;

namespace ArpgBase.Actions;

public sealed record LootPlace(string ZoneId, string DifficultyId, int Level, RiftTicket? Rift = null);

[JsonPolymorphic(TypeDiscriminatorPropertyName = "kind")]
[JsonDerivedType(typeof(KillLoot), "kill")]
[JsonDerivedType(typeof(BossLoot), "boss")]
[JsonDerivedType(typeof(TreasureLoot), "treasure")]
[JsonDerivedType(typeof(RiftCompletionLoot), "riftCompletion")]
[JsonDerivedType(typeof(RiftBossLoot), "riftBoss")]
public abstract record LootSource(LootPlace Place);

public sealed record KillLoot(LootPlace Place, string EnemyId, bool IsElite, bool IsBoss) : LootSource(Place);

public sealed record BossLoot(LootPlace Place, string EnemyId) : LootSource(Place);

public sealed record TreasureLoot(
    LootPlace Place,
    int ItemCount,
    LootQuality Quality,
    float GoldMultiplier,
    int EssenceRolls,
    float ExtraRarityBonus) : LootSource(Place);

public sealed record RiftCompletionLoot(LootPlace Place, bool IsInTime) : LootSource(Place);

public sealed record RiftBossLoot(LootPlace Place) : LootSource(Place);
