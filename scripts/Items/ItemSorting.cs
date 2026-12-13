using ArpgBase.Core;

namespace ArpgBase.Items;

public enum ItemSortOrder
{
    Rarity,
    Type,
    Level,
    Class
}

public static class ItemSorting
{
    public static List<ItemInstance> Sort(IEnumerable<ItemInstance> items, GameCatalog catalog)
    {
        return Sort(items, catalog, ItemSortOrder.Rarity);
    }

    public static List<ItemInstance> Sort(IEnumerable<ItemInstance> items, GameCatalog catalog, ItemSortOrder order)
    {
        var rarityOrder = catalog.Rarities.Select(rarity => rarity.Id).ToList();
        var orderedItems = order switch
        {
            ItemSortOrder.Type => items.OrderBy(item => catalog.GetItem(item.DefinitionId).Slot),
            ItemSortOrder.Level => items.OrderByDescending(item => item.ItemLevel),
            ItemSortOrder.Class => items.OrderBy(item => catalog.GetItem(item.DefinitionId).ClassId ?? string.Empty),
            _ => items.OrderByDescending(item => rarityOrder.IndexOf(item.RarityId))
        };
        return orderedItems
            .ThenByDescending(item => rarityOrder.IndexOf(item.RarityId))
            .ThenBy(item => catalog.GetItem(item.DefinitionId).Slot)
            .ThenBy(item => item.DefinitionId)
            .ThenByDescending(item => item.ItemLevel)
            .ToList();
    }
}
