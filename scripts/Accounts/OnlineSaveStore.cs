using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Persistence;

namespace ArpgBase.Accounts;

public sealed class OnlineSaveStore : ISaveStore, ICharacterRepository
{
    private readonly List<string> _slotNames = [];
    private readonly Dictionary<string, JsonElement> _characters = [];
    private readonly Dictionary<AccountDocument, JsonElement> _documents = [];
    private readonly HashSet<string> _changedSlotNames = [];
    private readonly HashSet<string> _archivedSlotNames = [];
    private readonly HashSet<AccountDocument> _changedDocuments = [];

    private long _revision;
    private SaveBatch? _batchInFlight;

    public OnlineSaveStore(AccountSnapshot snapshot)
    {
        _revision = snapshot.Revision;
        foreach (var character in snapshot.Characters)
        {
            var slotName = ToSlotName(character.Id);
            _slotNames.Add(slotName);
            _characters[slotName] = character.Content;
        }

        Remember(AccountDocument.StashTabs, snapshot.Stash);
        Remember(AccountDocument.StashCurrencies, snapshot.Currencies);
        Remember(AccountDocument.Wallet, snapshot.Wallet);
    }

    public ICharacterRepository Characters => this;

    public bool HasUnsentChanges => _batchInFlight is not null || HasNewChanges;

    private bool HasNewChanges =>
        _changedSlotNames.Count > 0 || _archivedSlotNames.Count > 0 || _changedDocuments.Count > 0;

    public TContent? Read<TContent>(AccountDocument document)
        where TContent : class
    {
        return _documents.TryGetValue(document, out var content) ? Deserialize<TContent>(content) : null;
    }

    public void Write<TContent>(AccountDocument document, TContent content)
        where TContent : class
    {
        _documents[document] = Serialize(content);
        _changedDocuments.Add(document);
    }

    public IReadOnlyList<string> ListSlots() => _slotNames.ToList();

    public CharacterSave? Find(string slotName)
    {
        return _characters.TryGetValue(slotName, out var content) ? Deserialize<CharacterSave>(content) : null;
    }

    public void Store(string slotName, CharacterSave save)
    {
        if (!_characters.ContainsKey(slotName))
        {
            _slotNames.Add(slotName);
        }

        _characters[slotName] = Serialize(save);
        _changedSlotNames.Add(slotName);
    }

    public void Archive(string slotName)
    {
        _slotNames.Remove(slotName);
        _characters.Remove(slotName);
        _changedSlotNames.Remove(slotName);
        _archivedSlotNames.Add(slotName);
    }

    public SaveBatch? TakeBatch()
    {
        if (_batchInFlight is not null || !HasNewChanges)
        {
            return _batchInFlight;
        }

        _batchInFlight = new SaveBatch(
            Guid.NewGuid(),
            _revision,
            _changedSlotNames.Select(slotName => new CharacterDocument(Guid.Parse(slotName), _characters[slotName])).ToList(),
            _archivedSlotNames.Select(Guid.Parse).ToList(),
            FindChanged(AccountDocument.StashTabs),
            FindChanged(AccountDocument.StashCurrencies),
            FindChanged(AccountDocument.Wallet));
        _changedSlotNames.Clear();
        _archivedSlotNames.Clear();
        _changedDocuments.Clear();
        return _batchInFlight;
    }

    public void ConfirmBatch(SaveReceipt receipt)
    {
        _revision = receipt.Revision;
        _batchInFlight = null;
    }

    private JsonElement? FindChanged(AccountDocument document)
    {
        return _changedDocuments.Contains(document) ? _documents[document] : null;
    }

    private void Remember(AccountDocument document, JsonElement? content)
    {
        if (content is { } knownContent)
        {
            _documents[document] = knownContent;
        }
    }

    private static string ToSlotName(Guid characterId) => characterId.ToString("N");

    private static JsonElement Serialize<TContent>(TContent content)
    {
        return JsonSerializer.SerializeToElement(content, SafeJsonFile.SerializerOptions);
    }

    private static TContent? Deserialize<TContent>(JsonElement content)
        where TContent : class
    {
        try
        {
            return content.Deserialize<TContent>(SafeJsonFile.SerializerOptions);
        }
        catch (JsonException exception)
        {
            GameLog.ReportError($"Save online não reconhecido: {exception.Message}");
            return null;
        }
    }
}
