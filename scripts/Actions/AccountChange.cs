using ArpgBase.Items;
using ArpgBase.Persistence;
using ArpgBase.Players;

namespace ArpgBase.Actions;

public sealed record AccountChange
{
    public List<ItemInstance> AddedItems { get; init; } = [];
    public List<ItemInstance> ChangedItems { get; init; } = [];
    public List<Guid> RemovedItemIds { get; init; } = [];
    public Dictionary<string, int> Essences { get; init; } = [];
    public Dictionary<string, int> Gems { get; init; } = [];
    public Dictionary<string, int> BossFragments { get; init; } = [];
    public Dictionary<string, int> TormentKeys { get; init; } = [];
    public Dictionary<PotionType, int> Potions { get; init; } = [];
    public List<string> EffectPotionIds { get; init; } = [];
    public List<string> ClaimedQuestIds { get; init; } = [];
    public int Level { get; init; }
    public float Experience { get; init; }
    public int ParagonLevel { get; init; }
    public float ParagonExperience { get; init; }
    public long Gold { get; init; }
    public long HunterMarks { get; init; }
    public int StashTabCount { get; init; }

    public static AccountChange Compare(CharacterSave before, CharacterSave after)
    {
        var knownItems = before.Inventory.ToDictionary(item => item.Id);
        var remainingIds = after.Inventory.Select(item => item.Id).ToHashSet();
        return new AccountChange
        {
            AddedItems = after.Inventory.Where(item => !knownItems.ContainsKey(item.Id)).ToList(),
            ChangedItems = after.Inventory
                .Where(item => knownItems.TryGetValue(item.Id, out var knownItem) && !ReferenceEquals(item, knownItem))
                .ToList(),
            RemovedItemIds = knownItems.Keys.Where(itemId => !remainingIds.Contains(itemId)).ToList(),
            Essences = CompareCounts(before.Essences, after.Essences),
            Gems = CompareCounts(before.Gems, after.Gems),
            BossFragments = CompareCounts(before.BossFragments, after.BossFragments),
            TormentKeys = CompareCounts(before.TormentKeys, after.TormentKeys),
            Potions = CompareCounts(before.Potions, after.Potions),
            EffectPotionIds = after.OwnedEffectPotionIds.Except(before.OwnedEffectPotionIds).ToList(),
            ClaimedQuestIds = after.ClaimedQuestIds.Except(before.ClaimedQuestIds).ToList(),
            Level = after.Level,
            Experience = after.Experience,
            ParagonLevel = after.ParagonLevel,
            ParagonExperience = after.ParagonExperience
        };
    }

    public void ApplyTo(Character character, AccountWallet wallet, AccountStash stash)
    {
        stash.ReplaceItems(ChangedItems.Where(item => !character.Carries(item.Id)).ToList());
        stash.RemoveItems(RemovedItemIds.Where(itemId => !character.Carries(itemId)).ToList());
        character.ApplyChange(this);
        wallet.ApplyChange(Gold, HunterMarks);
        for (var tabIndex = 0; tabIndex < StashTabCount; tabIndex++)
        {
            stash.AddTab();
        }
    }

    private static Dictionary<TKey, int> CompareCounts<TKey>(
        IReadOnlyDictionary<TKey, int> before, IReadOnlyDictionary<TKey, int> after)
        where TKey : notnull
    {
        return before.Keys
            .Union(after.Keys)
            .Select(key => (Key: key, Change: after.GetValueOrDefault(key) - before.GetValueOrDefault(key)))
            .Where(entry => entry.Change != 0)
            .ToDictionary(entry => entry.Key, entry => entry.Change);
    }
}
