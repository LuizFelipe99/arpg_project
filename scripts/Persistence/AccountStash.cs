using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Persistence;

public sealed class AccountStash(string accountDirectory, GameCatalog catalog, Action saveCharacter)
{
    public const int Capacity = 120;

    private readonly string _path = Path.Combine(accountDirectory, "stash.json");
    private readonly string _backupPath = Path.Combine(accountDirectory, "stash.backup.json");
    private List<ItemInstance> _items = [];

    public event Action? Changed;

    public IReadOnlyList<ItemInstance> Items => _items;

    public void Reload()
    {
        _items = (SafeJsonFile.Read<List<ItemInstance>>(_path, _backupPath) ?? [])
            .Where(catalog.Recognizes)
            .Select(new LegacyItemUpgrader(catalog).Upgrade)
            .ToList();
        Changed?.Invoke();
    }

    public StashTransferResult Deposit(ItemInstance item, Character character)
    {
        if (_items.Count >= Capacity)
        {
            return StashTransferResult.DestinationFull;
        }

        if (!character.Inventory.Contains(item) || !TryReplaceItems([.. _items, item]))
        {
            return StashTransferResult.Failed;
        }

        character.Discard(item);
        saveCharacter();
        return StashTransferResult.Completed;
    }

    public StashTransferResult Withdraw(ItemInstance item, Character character)
    {
        if (!character.TryCollect(item))
        {
            return StashTransferResult.DestinationFull;
        }

        saveCharacter();
        if (TryReplaceItems(_items.Where(storedItem => storedItem.Id != item.Id).ToList()))
        {
            return StashTransferResult.Completed;
        }

        character.Discard(item);
        saveCharacter();
        return StashTransferResult.Failed;
    }

    public void Sort()
    {
        TryReplaceItems(ItemSorting.Sort(_items, catalog));
    }

    private bool TryReplaceItems(List<ItemInstance> items)
    {
        try
        {
            SafeJsonFile.Write(_path, _backupPath, items);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar o baú: {exception.Message}");
            return false;
        }

        _items = items;
        Changed?.Invoke();
        return true;
    }
}
