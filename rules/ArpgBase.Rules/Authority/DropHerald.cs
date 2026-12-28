using ArpgBase.Actions;
using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Authority;

public sealed class DropHerald(GameCatalog catalog)
{
    public IReadOnlyList<ItemInstance> FindAnnouncedItems(ActionOutcome? outcome)
    {
        return (outcome?.Loot ?? [])
            .SelectMany(bundle => bundle.Items)
            .Select(lootItem => lootItem.Item)
            .Where(item => catalog.GetRarity(item.RarityId).IsAnnouncedToEveryone)
            .ToList();
    }

    public static string DescribeFinder(string? characterName, string accountName)
    {
        return ChatItemMark.Clean(characterName, hasItem: false) is { } heroName
            ? $"{heroName} ({accountName})"
            : accountName;
    }
}
