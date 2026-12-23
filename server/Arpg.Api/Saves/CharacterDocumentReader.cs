using System.Text.Json;

namespace Arpg.Api.Saves;

public sealed record CharacterSummary(string Name, string? ClassId, int Level);

public static class CharacterDocumentReader
{
    public const int MaximumCharacterCount = 12;
    public const int MaximumNameLength = 16;

    private const int MaximumClassIdLength = 40;
    private const string UnsupportedCharacter = "\\u0000";

    public static CharacterSummary? Read(JsonElement content)
    {
        if (!IsStorable(content))
        {
            return null;
        }

        var name = ReadText(content, "name");
        var classId = ReadText(content, "classId");
        var hasLevel = content.TryGetProperty("level", out var levelElement)
            && levelElement.ValueKind == JsonValueKind.Number;
        if (!hasLevel || !levelElement.TryGetInt32(out var level) || level < 1)
        {
            return null;
        }

        return name?.Length is >= 1 and <= MaximumNameLength && (classId?.Length ?? 0) <= MaximumClassIdLength
            ? new CharacterSummary(name, classId, level)
            : null;
    }

    public static bool IsStorable(JsonElement content)
    {
        return content.ValueKind == JsonValueKind.Object
            && !content.GetRawText().Contains(UnsupportedCharacter, StringComparison.Ordinal);
    }

    private static string? ReadText(JsonElement content, string propertyName)
    {
        return content.TryGetProperty(propertyName, out var element) && element.ValueKind == JsonValueKind.String
            ? element.GetString()
            : null;
    }
}
