using ArpgBase.Persistence;

namespace ArpgBase.Authority;

public sealed class MemorySaveStore(AccountState state) : ISaveStore
{
    private readonly Dictionary<AccountDocument, object?> _documents = new()
    {
        [AccountDocument.StashTabs] = state.Stash,
        [AccountDocument.StashCurrencies] = state.Currencies,
        [AccountDocument.Wallet] = state.Wallet
    };

    public ICharacterRepository Characters =>
        throw new NotSupportedException("O servidor lê os personagens direto da conta.");

    public TContent? Read<TContent>(AccountDocument document)
        where TContent : class
    {
        return _documents.GetValueOrDefault(document) as TContent;
    }

    public void Write<TContent>(AccountDocument document, TContent content)
        where TContent : class
    {
        _documents[document] = content;
    }
}
