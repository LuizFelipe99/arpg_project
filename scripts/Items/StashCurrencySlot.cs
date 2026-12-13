namespace ArpgBase.Items;

public enum CurrencyKind
{
    Essence
}

public sealed record StashCurrencySlot(CurrencyKind Kind, string CurrencyId, string GroupId, int Row, int Column);
