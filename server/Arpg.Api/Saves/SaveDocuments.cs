using System.Text.Json;
using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Persistence;

namespace Arpg.Api.Saves;

public static class SaveDocuments
{
    private const string UnsupportedCharacter = "\\u0000";

    private static readonly JsonSerializerOptions Options = new(SafeJsonFile.SerializerOptions) { WriteIndented = false };

    public static string Write<TContent>(TContent content) => JsonSerializer.Serialize(content, Options);

    public static JsonElement ToElement<TContent>(TContent content) => JsonSerializer.SerializeToElement(content, Options);

    public static JsonElement Parse(string content) => JsonSerializer.Deserialize<JsonElement>(content);

    public static JsonElement? ParseOptional(string? content) => content is null ? null : Parse(content);

    public static TContent Read<TContent>(string content)
    {
        return JsonSerializer.Deserialize<TContent>(content, Options) ?? throw new JsonException("Documento vazio.");
    }

    public static TContent? ReadOptional<TContent>(string? content)
        where TContent : class
    {
        return content is null ? null : Read<TContent>(content);
    }

    public static TContent Receive<TContent>(JsonElement content) => Read<TContent>(ReceiveText(content));

    public static GameAction ReceiveAction(JsonElement content) => ActionDocument.Read(ReceiveText(content));

    private static string ReceiveText(JsonElement content)
    {
        var text = content.GetRawText();
        return text.Contains(UnsupportedCharacter, StringComparison.Ordinal)
            ? throw new JsonException("Caractere não aceito.")
            : text;
    }
}
