using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Inspection;

public sealed class AccountInspector(GameCatalog catalog, SaveLimits limits)
{
    private readonly CharacterInspector _characterInspector = new(catalog);
    private readonly ItemInspector _itemInspector = new(catalog);

    public string? FindProblem(AccountContents accepted, AccountContents received)
    {
        var acceptedItems = accepted.ListItems().OfType<ItemInstance>().DistinctBy(item => item.Id).ToDictionary(item => item.Id);
        return FindCharacterProblem(accepted, received, acceptedItems)
            ?? FindStashProblem(accepted.Stash, received.Stash, acceptedItems)
            ?? FindRepeatedItem(received);
    }

    private string? FindCharacterProblem(
        AccountContents accepted, AccountContents received, Dictionary<Guid, ItemInstance> acceptedItems)
    {
        foreach (var (characterId, save) in received.Characters)
        {
            var acceptedSave = accepted.Characters.GetValueOrDefault(characterId);
            if (ReferenceEquals(acceptedSave, save))
            {
                continue;
            }

            if (acceptedSave is null && save.Level > limits.MaximumFirstLevel)
            {
                return $"{save.Name}: personagem novo já no nível {save.Level}";
            }

            var problem = _characterInspector.FindProblem(save)
                ?? FindItemProblem(AccountContents.ListItems(save), acceptedItems);
            if (problem is not null)
            {
                return $"{save.Name}: {problem}";
            }
        }

        return null;
    }

    private string? FindStashProblem(
        StashSave? acceptedStash, StashSave? receivedStash, Dictionary<Guid, ItemInstance> acceptedItems)
    {
        if (receivedStash is null || ReferenceEquals(acceptedStash, receivedStash))
        {
            return null;
        }

        var tabs = receivedStash.Tabs ?? [];
        if (tabs.Count > catalog.Stash.MaximumTabCount
            || tabs.Any(tab => tab is null || (tab.Items ?? []).Count > catalog.Stash.TabCapacity))
        {
            return "baú maior do que o permitido";
        }

        var problem = FindItemProblem(AccountContents.ListItems(receivedStash), acceptedItems);
        return problem is null ? null : $"baú: {problem}";
    }

    private string? FindItemProblem(
        IEnumerable<ItemInstance?> items, Dictionary<Guid, ItemInstance> acceptedItems)
    {
        return items
            .Select(item => _itemInspector.FindProblem(
                item, item is null ? null : acceptedItems.GetValueOrDefault(item.Id)))
            .FirstOrDefault(problem => problem is not null);
    }

    private static string? FindRepeatedItem(AccountContents received)
    {
        var knownIds = new HashSet<Guid>();
        var repeatedItem = received.ListItems().OfType<ItemInstance>().FirstOrDefault(item => !knownIds.Add(item.Id));
        return repeatedItem is null ? null : $"item repetido {repeatedItem.DefinitionId}";
    }
}
