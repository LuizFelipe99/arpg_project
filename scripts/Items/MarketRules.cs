namespace ArpgBase.Items;

public sealed record MarketRules(int ListingDays, int MaximumListings, long MaximumPrice, int PageSize)
{
    public const string GoldId = "gold";
    public const int MaximumSearchLength = 60;
    public const int MaximumFilterCount = 8;
    public const int MaximumBudgetCount = 100;

    public bool Accepts(long price, int? currencyStackLimit = null)
    {
        return price >= 1L && price <= (currencyStackLimit ?? MaximumPrice);
    }
}
