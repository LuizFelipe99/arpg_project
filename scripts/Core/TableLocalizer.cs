using System.Text.Json;
using System.Text.Json.Nodes;

namespace ArpgBase.Core;

public static class TableLocalizer
{
    private static readonly HashSet<string> TextProperties =
    [
        "name", "shortName", "feminineName", "suffix", "description", "summary", "title", "text", "lore", "page",
        "greeting", "farewell", "completion", "story", "giver", "effectName", "effectDescription", "shieldMessage",
        "requirement", "focus", "treeName", "arenaName", "prologue", "zoneLines", "awakening", "defeat"
    ];

    public static string Translate(string tableContent)
    {
        if (!Localization.IsTranslating || JsonNode.Parse(tableContent) is not { } table)
        {
            return tableContent;
        }

        TranslateNode(table, false);
        return table.ToJsonString();
    }

    private static void TranslateNode(JsonNode? node, bool isText)
    {
        switch (node)
        {
            case JsonObject content:
                foreach (var (propertyName, value) in content.ToList())
                {
                    TranslateNode(value, isText || TextProperties.Contains(propertyName));
                }

                return;
            case JsonArray items:
                foreach (var item in items.ToList())
                {
                    TranslateNode(item, isText);
                }

                return;
            case JsonValue value when isText && value.GetValueKind() == JsonValueKind.String:
                value.ReplaceWith(JsonValue.Create(Localization.Localize(value.GetValue<string>())));
                return;
        }
    }
}
