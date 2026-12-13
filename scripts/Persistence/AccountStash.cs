using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Players;
using Godot;

namespace ArpgBase.Persistence;

public sealed class AccountStash(string accountDirectory, GameCatalog catalog, Action saveCharacter)
{
    private const int MaximumNameLength = 24;

    private readonly string _path = Path.Combine(accountDirectory, "stash_tabs.json");
    private readonly string _backupPath = Path.Combine(accountDirectory, "stash_tabs.backup.json");
    private readonly string _legacyPath = Path.Combine(accountDirectory, "stash.json");
    private readonly string _legacyBackupPath = Path.Combine(accountDirectory, "stash.backup.json");
    private StashSave _save = new();

    public event Action? Changed;

    public StashRules Rules => catalog.Stash;
    public IReadOnlyList<StashTabSave> Tabs => _save.Tabs;
    public bool CanBuyTab => _save.Tabs.Count < Rules.MaximumTabCount;
    public long NextTabPrice => Rules.CalculateTabPrice(_save.Tabs.Count);

    public void Reload()
    {
        var storedSave = SafeJsonFile.Read<StashSave>(_path, _backupPath) ?? ConvertLegacyStash();
        _save = new StashSave { Tabs = PrepareTabs(storedSave.Tabs) };
        Changed?.Invoke();
    }

    public int CountItems(int tabIndex) => _save.Tabs[tabIndex].Items.Count;

    public ItemInstance? FindItem(int tabIndex, int position)
    {
        return _save.Tabs[tabIndex].Items.GetValueOrDefault(position);
    }

    public StashTransferResult Deposit(ItemInstance item, Character character, int tabIndex)
    {
        if (FindFreePosition(_save.Tabs[tabIndex]) is not { } position)
        {
            return StashTransferResult.DestinationFull;
        }

        var tab = _save.Tabs[tabIndex];
        var storedItems = new Dictionary<int, ItemInstance>(tab.Items) { [position] = item };
        if (!character.Inventory.Contains(item) || !TryReplaceTab(tabIndex, tab with { Items = storedItems }))
        {
            return StashTransferResult.Failed;
        }

        character.Discard(item);
        saveCharacter();
        return StashTransferResult.Completed;
    }

    public StashTransferResult DepositByAffinity(ItemInstance item, Character character, int fallbackTabIndex)
    {
        return Deposit(item, character, FindAffinityTab(item, _save.Tabs) ?? fallbackTabIndex);
    }

    public StashDepositSummary DepositAll(Character character, int fallbackTabIndex)
    {
        var tabs = _save.Tabs.Select(tab => tab with { Items = new Dictionary<int, ItemInstance>(tab.Items) }).ToList();
        var depositedItems = new List<ItemInstance>();
        var skippedCount = 0;
        foreach (var item in character.Inventory.Where(item => !character.IsLocked(item)))
        {
            var tabIndex = FindAffinityTab(item, tabs) ?? fallbackTabIndex;
            if (FindFreePosition(tabs[tabIndex]) is not { } position)
            {
                skippedCount++;
                continue;
            }

            tabs[tabIndex].Items[position] = item;
            depositedItems.Add(item);
        }

        if (depositedItems.Count == 0)
        {
            return new StashDepositSummary(0, skippedCount, false);
        }

        if (!TryReplaceSave(_save with { Tabs = tabs }))
        {
            return new StashDepositSummary(0, skippedCount, true);
        }

        depositedItems.ForEach(character.Discard);
        saveCharacter();
        return new StashDepositSummary(depositedItems.Count, skippedCount, false);
    }

    public void ChangeAffinity(int tabIndex, StashTabAffinity affinity)
    {
        TryReplaceTab(tabIndex, _save.Tabs[tabIndex] with { Affinity = affinity.IsEmpty ? null : affinity });
    }

    public StashTransferResult Withdraw(ItemInstance item, Character character)
    {
        if (FindLocation(item) is not { } location)
        {
            return StashTransferResult.Failed;
        }

        var (tabIndex, position) = location;
        if (!character.TryCollect(item))
        {
            return StashTransferResult.DestinationFull;
        }

        saveCharacter();
        var tab = _save.Tabs[tabIndex];
        var remainingItems = new Dictionary<int, ItemInstance>(tab.Items);
        remainingItems.Remove(position);
        if (TryReplaceTab(tabIndex, tab with { Items = remainingItems }))
        {
            return StashTransferResult.Completed;
        }

        character.Discard(item);
        saveCharacter();
        return StashTransferResult.Failed;
    }

    public bool TryMove(StashLocation source, StashLocation destination)
    {
        if (source == destination || FindItem(source.TabIndex, source.Position) is not { } movedItem)
        {
            return false;
        }

        var tabs = _save.Tabs.ToList();
        var sourceItems = new Dictionary<int, ItemInstance>(tabs[source.TabIndex].Items);
        sourceItems.Remove(source.Position);
        tabs[source.TabIndex] = tabs[source.TabIndex] with { Items = sourceItems };
        var destinationItems = new Dictionary<int, ItemInstance>(tabs[destination.TabIndex].Items);
        if (destinationItems.Remove(destination.Position, out var displacedItem))
        {
            sourceItems[source.Position] = displacedItem;
        }

        destinationItems[destination.Position] = movedItem;
        tabs[destination.TabIndex] = tabs[destination.TabIndex] with { Items = destinationItems };
        return TryReplaceSave(_save with { Tabs = tabs });
    }

    public bool TryMoveToTab(StashLocation source, int destinationTabIndex)
    {
        if (source.TabIndex == destinationTabIndex
            || FindFreePosition(_save.Tabs[destinationTabIndex]) is not { } freePosition)
        {
            return false;
        }

        return TryMove(source, new StashLocation(destinationTabIndex, freePosition));
    }

    public void Sort(int tabIndex, ItemSortOrder order)
    {
        var tab = _save.Tabs[tabIndex];
        var sortedItems = ItemSorting.Sort(tab.Items.Values, catalog, order)
            .Select((item, position) => (item, position))
            .ToDictionary(entry => entry.position, entry => entry.item);
        TryReplaceTab(tabIndex, tab with { Items = sortedItems });
    }

    public void Rename(int tabIndex, string name)
    {
        var trimmedName = name.Trim();
        if (trimmedName.Length == 0)
        {
            return;
        }

        var shortenedName = trimmedName[..Math.Min(trimmedName.Length, MaximumNameLength)];
        TryReplaceTab(tabIndex, _save.Tabs[tabIndex] with { Name = shortenedName });
    }

    public void Recolor(int tabIndex, string colorHex)
    {
        TryReplaceTab(tabIndex, _save.Tabs[tabIndex] with { ColorHex = colorHex });
    }

    public bool TryBuyTab(AccountWallet wallet)
    {
        if (!CanBuyTab)
        {
            return false;
        }

        var price = NextTabPrice;
        if (wallet.Gold < price || !wallet.TryExchange(-price))
        {
            return false;
        }

        var tabs = _save.Tabs.Append(CreateTab(_save.Tabs.Count)).ToList();
        if (TryReplaceSave(_save with { Tabs = tabs }))
        {
            return true;
        }

        wallet.TryExchange(price);
        return false;
    }

    private int? FindAffinityTab(ItemInstance item, IReadOnlyList<StashTabSave> tabs)
    {
        for (var tabIndex = 0; tabIndex < tabs.Count; tabIndex++)
        {
            var tab = tabs[tabIndex];
            if (tab.Affinity is { } affinity && affinity.Accepts(item, catalog) && FindFreePosition(tab) is not null)
            {
                return tabIndex;
            }
        }

        return null;
    }

    private StashLocation? FindLocation(ItemInstance item)
    {
        for (var tabIndex = 0; tabIndex < _save.Tabs.Count; tabIndex++)
        {
            foreach (var (position, storedItem) in _save.Tabs[tabIndex].Items)
            {
                if (storedItem.Id == item.Id)
                {
                    return new StashLocation(tabIndex, position);
                }
            }
        }

        return null;
    }

    private int? FindFreePosition(StashTabSave tab)
    {
        return Enumerable.Range(0, Rules.TabCapacity)
            .Cast<int?>()
            .FirstOrDefault(position => !tab.Items.ContainsKey(position!.Value));
    }

    private StashSave ConvertLegacyStash()
    {
        var legacyItems = SafeJsonFile.Read<List<ItemInstance>>(_legacyPath, _legacyBackupPath) ?? [];
        var tabCount = Math.Max(Rules.StartingTabCount, (legacyItems.Count + Rules.TabCapacity - 1) / Rules.TabCapacity);
        var tabs = Enumerable.Range(0, tabCount)
            .Select(tabIndex => CreateTab(tabIndex) with
            {
                Items = legacyItems
                    .Skip(tabIndex * Rules.TabCapacity)
                    .Take(Rules.TabCapacity)
                    .Select((item, position) => (item, position))
                    .ToDictionary(entry => entry.position, entry => entry.item)
            })
            .ToList();
        return new StashSave { Tabs = tabs };
    }

    private List<StashTabSave> PrepareTabs(List<StashTabSave>? storedTabs)
    {
        var upgrader = new LegacyItemUpgrader(catalog);
        var tabs = (storedTabs ?? [])
            .Select(tab => tab with { Items = PlaceItems(tab.Items ?? [], upgrader) })
            .ToList();
        while (tabs.Count < Rules.StartingTabCount)
        {
            tabs.Add(CreateTab(tabs.Count));
        }

        return tabs;
    }

    private Dictionary<int, ItemInstance> PlaceItems(
        Dictionary<int, ItemInstance> storedItems,
        LegacyItemUpgrader upgrader)
    {
        var recognizedItems = storedItems
            .Where(entry => entry.Value is not null && catalog.Recognizes(entry.Value))
            .ToList();
        var placedItems = recognizedItems
            .Where(entry => entry.Key >= 0 && entry.Key < Rules.TabCapacity)
            .ToDictionary(entry => entry.Key, entry => upgrader.Upgrade(entry.Value));
        var misplacedItems = recognizedItems.Where(entry => entry.Key < 0 || entry.Key >= Rules.TabCapacity);
        var nextPosition = 0;
        foreach (var (storedPosition, item) in misplacedItems)
        {
            while (nextPosition < Rules.TabCapacity && placedItems.ContainsKey(nextPosition))
            {
                nextPosition++;
            }

            placedItems[nextPosition < Rules.TabCapacity ? nextPosition : storedPosition] = upgrader.Upgrade(item);
        }

        return placedItems;
    }

    private StashTabSave CreateTab(int tabIndex)
    {
        return new StashTabSave
        {
            Name = $"Aba {tabIndex + 1}",
            ColorHex = Rules.PickDefaultColor(tabIndex)
        };
    }

    private bool TryReplaceTab(int tabIndex, StashTabSave tab)
    {
        var tabs = _save.Tabs.ToList();
        tabs[tabIndex] = tab;
        return TryReplaceSave(_save with { Tabs = tabs });
    }

    private bool TryReplaceSave(StashSave save)
    {
        try
        {
            SafeJsonFile.Write(_path, _backupPath, save);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar o baú: {exception.Message}");
            return false;
        }

        _save = save;
        Changed?.Invoke();
        return true;
    }
}

public readonly record struct StashLocation(int TabIndex, int Position);

public readonly record struct StashDepositSummary(int DepositedCount, int SkippedCount, bool HasFailed);
