using ArpgBase.Core;

namespace ArpgBase.Items;

public sealed record CurrencyDisplay(string Id, string Name, string Description, string IconPath)
{
    public static IEnumerable<CurrencyDisplay> List(GameCatalog catalog)
    {
        return catalog.Essences.Select(FromEssence).Concat(catalog.Gems.Select(FromGem));
    }

    public static CurrencyDisplay? Find(string currencyId, GameCatalog catalog)
    {
        if (catalog.FindEssence(currencyId) is { } essence)
        {
            return FromEssence(essence);
        }

        return catalog.FindGem(currencyId) is { } gem ? FromGem(gem) : null;
    }

    public static CurrencyDisplay FromEssence(EssenceDefinition essence)
    {
        return new CurrencyDisplay(essence.Id, essence.Name, essence.Description, essence.IconPath);
    }

    public static CurrencyDisplay FromGem(GemDefinition gem)
    {
        return new CurrencyDisplay(gem.Id, gem.Name, StatFormatter.GetLabel(gem.Type.Stat), gem.IconPath);
    }
}
