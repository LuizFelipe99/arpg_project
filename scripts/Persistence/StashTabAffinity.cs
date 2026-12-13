using ArpgBase.Core;
using ArpgBase.Items;

namespace ArpgBase.Persistence;

public sealed record StashTabAffinity
{
    public EquipmentSlot? Slot { get; init; }
    public string? ClassId { get; init; }
    public string? MinimumRarityId { get; init; }

    public bool IsEmpty => Slot is null && ClassId is null && MinimumRarityId is null;

    public bool Accepts(ItemInstance item, GameCatalog catalog)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        return (Slot is null || definition.Slot == Slot)
            && (ClassId is null || definition.ClassId == ClassId)
            && (MinimumRarityId is null || ReachesRarity(item, catalog));
    }

    private bool ReachesRarity(ItemInstance item, GameCatalog catalog)
    {
        var rarityOrder = catalog.Rarities.Select(rarity => rarity.Id).ToList();
        return rarityOrder.IndexOf(item.RarityId) >= rarityOrder.IndexOf(MinimumRarityId!);
    }
}
