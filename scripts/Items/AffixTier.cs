namespace ArpgBase.Items;

public sealed record AffixTier(int Number, int MinimumItemLevel, float Weight, string ColorHex)
{
    public string Label => $"T{Number}";
}
