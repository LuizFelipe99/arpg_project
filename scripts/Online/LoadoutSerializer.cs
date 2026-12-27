using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Online;

public sealed class LoadoutSerializer(GameCatalog catalog)
{
    private const int MaximumLength = 64_000;

    public string Serialize(Character character)
    {
        var loadout = character.ToSave() with
        {
            Experience = 0f,
            ParagonExperience = 0f,
            Inventory = [],
            Essences = [],
            Gems = [],
            BossFragments = [],
            TormentKeys = [],
            FoundUniqueIds = [],
            FoundMemoryIds = [],
            ReserveWeaponSet = [],
            LockedItemIds = [],
            Builds = [],
            UnlockedZoneIds = [],
            ClearedDifficultyIds = [],
            Potions = [],
            EffectPotionCharges = [],
            EnemyKills = [],
            Contracts = null,
            QuestProgress = [],
            ClaimedQuestIds = [],
            FollowedQuestId = null,
            AppliedStashTransferIds = []
        };
        return JsonSerializer.Serialize(loadout, SafeJsonFile.CompactOptions);
    }

    public CharacterSave? Deserialize(string serializedLoadout)
    {
        if (serializedLoadout.Length is 0 or > MaximumLength)
        {
            return null;
        }

        try
        {
            var loadout = JsonSerializer.Deserialize<CharacterSave>(serializedLoadout, SafeJsonFile.SerializerOptions);
            return loadout is null ? null : KeepRecognizedEquipment(loadout);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private CharacterSave KeepRecognizedEquipment(CharacterSave loadout)
    {
        var recognizedEquipment = (loadout.Equipment ?? [])
            .Where(entry => entry.Value is { Stats: not null, DefinitionId: not null, RarityId: not null })
            .Where(entry => catalog.Recognizes(entry.Value))
            .ToDictionary(entry => entry.Key, entry => entry.Value);
        return loadout with
        {
            Level = Math.Clamp(loadout.Level, 1, Character.MaximumLevel),
            Equipment = recognizedEquipment,
            ReserveWeaponSet = [],
            Inventory = []
        };
    }
}
