using System.Text.Json;
using ArpgBase.Actions;
using ArpgBase.Persistence;

namespace ArpgBase.Authority;

public static class ActionDocument
{
    private static readonly JsonSerializerOptions Options = new(SafeJsonFile.SerializerOptions)
    {
        RespectNullableAnnotations = true,
        RespectRequiredConstructorParameters = true
    };

    public static GameAction Read(string content)
    {
        return JsonSerializer.Deserialize<GameAction>(content, Options) ?? throw new JsonException("Ação vazia.");
    }
}
