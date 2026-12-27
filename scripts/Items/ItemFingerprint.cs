using System.Text.Json;
using ArpgBase.Persistence;

namespace ArpgBase.Items;

public static class ItemFingerprint
{
    public static string Create(ItemInstance item) => JsonSerializer.Serialize(item, SafeJsonFile.CompactOptions);
}
