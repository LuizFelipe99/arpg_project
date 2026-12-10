using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Online;

public sealed class TradeOfferSerializer(GameCatalog catalog)
{
    private const int MaximumLength = 32_000;

    public string Serialize(IReadOnlyList<ItemInstance> items)
    {
        return JsonSerializer.Serialize(items, SafeJsonFile.SerializerOptions);
    }

    public List<ItemInstance> Deserialize(string serializedItems)
    {
        if (serializedItems.Length > MaximumLength)
        {
            return [];
        }

        try
        {
            var items = JsonSerializer.Deserialize<List<ItemInstance?>>(serializedItems, SafeJsonFile.SerializerOptions);
            return (items ?? [])
                .OfType<ItemInstance>()
                .Where(item => item is { Stats: not null, DefinitionId: not null, RarityId: not null })
                .Where(catalog.Recognizes)
                .DistinctBy(item => item.Id)
                .Take(TradeSession.MaximumOfferSize)
                .ToList();
        }
        catch (JsonException)
        {
            return [];
        }
    }
}
