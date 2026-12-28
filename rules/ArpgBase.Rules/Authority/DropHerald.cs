using ArpgBase.Actions;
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
}
