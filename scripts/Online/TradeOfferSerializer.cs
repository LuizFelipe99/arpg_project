using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Online;

public sealed class TradeOfferSerializer(GameCatalog catalog)
{
    private const int MaximumLength = 32_000;

    private readonly ItemIntegrity _integrity = new(catalog);

    public string Serialize(IReadOnlyList<ItemInstance> items)
    {
        return JsonSerializer.Serialize(items, SafeJsonFile.CompactOptions);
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
                .Where(_integrity.IsWellFormed)
                .OfType<ItemInstance>()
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
