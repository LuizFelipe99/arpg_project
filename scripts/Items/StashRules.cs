namespace ArpgBase.Items;

public sealed record StashRules(
    int Columns,
    int Rows,
    int StartingTabCount,
    int MaximumTabCount,
    long FirstExtraTabPrice,
    float ExtraTabPriceGrowth,
    IReadOnlyList<string> TabColors)
{
    public int TabCapacity => Columns * Rows;

    public long CalculateTabPrice(int ownedTabCount)
    {
        var extraTabsOwned = Math.Max(0, ownedTabCount - StartingTabCount);
        return (long)MathF.Round(FirstExtraTabPrice * MathF.Pow(ExtraTabPriceGrowth, extraTabsOwned));
    }

    public string PickDefaultColor(int tabIndex) => TabColors[tabIndex % TabColors.Count];
}
