using ArpgBase.Core;

namespace ArpgBase.Items;

public static class ItemSorting
{
    public static List<ItemInstance> Sort(IEnumerable<ItemInstance> items, GameCatalog catalog)
    {
        var rarityOrder = catalog.Rarities.Select(rarity => rarity.Id).ToList();
        return items
            .OrderByDescending(item => rarityOrder.IndexOf(item.RarityId))
            .ThenBy(item => catalog.GetItem(item.DefinitionId).Slot)
            .ThenBy(item => item.DefinitionId)
            .ThenByDescending(item => item.ItemLevel)
            .ToList();
    }
}
