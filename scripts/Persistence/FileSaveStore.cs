namespace ArpgBase.Persistence;

public sealed class FileSaveStore(string characterDirectory, string accountDirectory) : ISaveStore
{
    public ICharacterRepository Characters { get; } = new JsonCharacterRepository(characterDirectory);

    public TContent? Read<TContent>(AccountDocument document)
        where TContent : class
    {
        return SafeJsonFile.Read<TContent>(GetPath(document), GetBackupPath(document));
    }

    public void Write<TContent>(AccountDocument document, TContent content)
        where TContent : class
    {
        SafeJsonFile.Write(GetPath(document), GetBackupPath(document), content);
    }

    private string GetPath(AccountDocument document) => Path.Combine(accountDirectory, $"{GetFileName(document)}.json");

    private string GetBackupPath(AccountDocument document)
    {
        return Path.Combine(accountDirectory, $"{GetFileName(document)}.backup.json");
    }

    private static string GetFileName(AccountDocument document)
    {
        return document switch
        {
            AccountDocument.StashTabs => "stash_tabs",
            AccountDocument.StashCurrencies => "stash_currencies",
            AccountDocument.Wallet => "wallet",
            AccountDocument.LegacyStash => "stash",
            _ => throw new ArgumentOutOfRangeException(nameof(document), document, null)
        };
    }
}
