namespace ArpgBase.Items;

public enum CurrencyKind
{
    Essence,
    Gem
}

public sealed record StashCurrencySlot(CurrencyKind Kind, string CurrencyId, string GroupId, int Row, int Column);
