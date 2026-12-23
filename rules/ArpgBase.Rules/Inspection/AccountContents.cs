using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Inspection;

public sealed record AccountContents(IReadOnlyDictionary<Guid, CharacterSave> Characters, StashSave? Stash)
{
    public IEnumerable<ItemInstance?> ListItems() => Characters.Values.SelectMany(ListItems).Concat(ListItems(Stash));

    public static IEnumerable<ItemInstance?> ListItems(CharacterSave save)
    {
        return (save.Inventory ?? [])
            .Concat((save.Equipment ?? []).Values)
            .Concat((save.ReserveWeaponSet ?? []).Values);
    }

    public static IEnumerable<ItemInstance?> ListItems(StashSave? stash)
    {
        return (stash?.Tabs ?? []).SelectMany(tab => (tab?.Items ?? []).Values);
    }
}
