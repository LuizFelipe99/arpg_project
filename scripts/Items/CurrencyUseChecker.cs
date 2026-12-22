using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed class CurrencyUseChecker(GameCatalog catalog, EssenceCrafter crafter)
{
    private readonly GemSocketer _socketer = new(catalog);

    public string? FindRejection(string currencyId, ItemInstance item)
    {
        return catalog.FindEssence(currencyId) is { } essence
            ? crafter.FindRejection(item, essence)
            : _socketer.FindSocketRejection(item);
    }

    public bool IsEssence(string currencyId) => catalog.FindEssence(currencyId) is not null;
}
