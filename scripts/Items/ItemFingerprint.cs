using System.Text.Json;
using ArpgBase.Persistence;

namespace ArpgBase.Items;

public static class ItemFingerprint
{
    private static readonly JsonSerializerOptions CompactOptions = new(SafeJsonFile.SerializerOptions)
    {
        WriteIndented = false
    };

    public static string Create(ItemInstance item) => JsonSerializer.Serialize(item, CompactOptions);
}
