using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class ItemForge(GameCatalog catalog, LootGenerator lootGenerator, Random random)
{
    public const int IngredientCount = 3;

    public RarityDefinition? FindNextRarity(string rarityId)
    {
        var forgeRarities = catalog.Rarities.Where(rarity => !rarity.IsUnique).ToList();
        var rarityIndex = forgeRarities.FindIndex(rarity => rarity.Id == rarityId);
        return rarityIndex < 0 ? null : forgeRarities.ElementAtOrDefault(rarityIndex + 1);
    }

    public bool HasSameType(ItemInstance firstItem, ItemInstance secondItem)
    {
        return catalog.GetItem(firstItem.DefinitionId).IsSameTypeAs(catalog.GetItem(secondItem.DefinitionId));
    }

    public IReadOnlyList<IReadOnlyList<ItemInstance>> FindForgeableGroups(
        IEnumerable<ItemInstance> items,
        string rarityId)
    {
        return items
            .Where(item => item.RarityId == rarityId)
            .GroupBy(item =>
            {
                var definition = catalog.GetItem(item.DefinitionId);
                return (definition.Slot, definition.IsTwoHanded);
            })
            .Where(group => group.Count() >= IngredientCount)
            .OrderByDescending(group => group.Count())
            .Select(group => group.OrderBy(item => item.ItemLevel).Take(IngredientCount).ToList())
            .ToList();
    }

    public int CalculateItemLevel(IReadOnlyCollection<ItemInstance> ingredients)
    {
        return (int)MathF.Round((float)ingredients.Average(ingredient => ingredient.ItemLevel));
    }

    public ItemInstance? Forge(IReadOnlyList<ItemInstance> ingredients)
    {
        var hasValidIngredients = ingredients.Count == IngredientCount
            && ingredients.DistinctBy(ingredient => ingredient.Id).Count() == IngredientCount
            && ingredients.All(ingredient => ingredient.RarityId == ingredients[0].RarityId)
            && ingredients.All(ingredient => HasSameType(ingredient, ingredients[0]));
        if (!hasValidIngredients || FindNextRarity(ingredients[0].RarityId) is not { } nextRarity)
        {
            return null;
        }

        var inheritedDefinition = catalog.GetItem(ingredients[random.Next(ingredients.Count)].DefinitionId);
        return lootGenerator.Create(inheritedDefinition, nextRarity, CalculateItemLevel(ingredients));
    }
}
