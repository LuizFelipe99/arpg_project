using System.Text.Json;
using ArpgBase.Actions;
using ArpgBase.Core;
using ArpgBase.Persistence;
using ArpgBase.Players;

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

    public bool HasUnsentChanges =>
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

    public ActionRequest? TakeRequest(Guid? characterId = null, GameAction? action = null, bool includesChanges = true)
    {
        if (action is null && !HasUnsentChanges)
        {
            return null;
        }

        return new ActionRequest(
            Guid.NewGuid(),
            _revision,
            includesChanges && HasUnsentChanges ? TakeChanges() : null,
            characterId,
            action is null ? null : Serialize(action));
    }

    public void Confirm(ActionReply reply)
    {
        _revision = reply.Revision;
        if (reply.CreatedCharacter is not { } character)
        {
            return;
        }

        var slotName = ToSlotName(character.Id);
        _slotNames.Add(slotName);
        _characters[slotName] = character.Content;
    }

    public ActionOutcome ReadOutcome(ActionReply reply)
    {
        var outcome = reply.Outcome is { } content ? Deserialize<ActionOutcome>(content) : null;
        return outcome is null
            ? ActionOutcome.Fail(Localize("O servidor não explicou o resultado."))
            : outcome with { FailureReason = LocalizeMessage(outcome.FailureReason) };
    }

    public AccountChange? ReadChange(ActionReply reply)
    {
        return reply.Change is { } content ? Deserialize<AccountChange>(content) : null;
    }

    public void Apply(AccountChange change, Guid characterId, GameCatalog catalog)
    {
        var slotName = ToSlotName(characterId);
        if (Find(slotName) is not { } save)
        {
            return;
        }

        var character = new Character(save, catalog);
        var stash = new AccountStash(this, catalog, () => { });
        stash.Reload();
        change.ApplyTo(character, new AccountWallet(this), stash);
        Store(slotName, character.ToSave());
    }

    private SaveBatch TakeChanges()
    {
        var changes = new SaveBatch(
            _changedSlotNames.Select(slotName => new CharacterDocument(Guid.Parse(slotName), _characters[slotName])).ToList(),
            _archivedSlotNames.Select(Guid.Parse).ToList(),
            FindChanged(AccountDocument.StashTabs),
            FindChanged(AccountDocument.StashCurrencies),
            FindChanged(AccountDocument.Wallet));
        _changedSlotNames.Clear();
        _archivedSlotNames.Clear();
        _changedDocuments.Clear();
        return changes;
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
