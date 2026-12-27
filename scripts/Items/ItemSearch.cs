using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class ItemSearch(GameCatalog catalog)
{
    public bool Matches(ItemInstance item, string query)
    {
        return SearchText.Matches(Describe(item), query);
    }

    public string Describe(ItemInstance item)
    {
        var definition = catalog.GetItem(item.DefinitionId);
        var className = catalog.Classes.FirstOrDefault(characterClass => characterClass.Id == definition.ClassId)?.Name;
        var statLabels = item.AllStats.Select(roll => StatFormatter.GetLabel(roll.Stat));
        var searchableParts = new[]
            {
                definition.Name,
                ItemTypeNames.Describe(definition),
                definition.Slot == EquipmentSlot.Weapon ? Localize("arma") : string.Empty,
                catalog.GetRarity(item.RarityId).Name,
                className ?? string.Empty
            }
            .Concat(statLabels);
        return string.Join(' ', searchableParts.SelectMany(part => new[] { part, ToEnglish(part) }).Distinct());
    }
}
