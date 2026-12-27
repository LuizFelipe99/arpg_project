namespace ArpgBase.Items;

public sealed record MarketRules(int ListingDays, int MaximumListings, long MaximumPrice, int PageSize)
{
    public const int MaximumSearchLength = 60;

    public bool Accepts(long price) => price >= 1L && price <= MaximumPrice;
}
