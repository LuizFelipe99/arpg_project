using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Items;
using ArpgBase.Persistence;

namespace ArpgBase.Accounts;

public static class OnlineItems
{
    public static ItemInstance? Read(JsonElement content, GameCatalog catalog)
    {
        try
        {
            var item = content.Deserialize<ItemInstance>(SafeJsonFile.SerializerOptions);
            return item is not null && catalog.Recognizes(item) ? item : null;
        }
        catch (JsonException)
        {
            return null;
        }
    }
}
