namespace ArpgBase.Persistence;

public enum AccountDocument
{
    StashTabs,
    StashCurrencies,
    Wallet,
    LegacyStash
}

public interface ISaveStore
{
    ICharacterRepository Characters { get; }

    TContent? Read<TContent>(AccountDocument document)
        where TContent : class;

    void Write<TContent>(AccountDocument document, TContent content)
        where TContent : class;
}
