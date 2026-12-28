namespace ArpgBase.Chat;

public static class ChatItemMark
{
    public const char Mark = '\uFFFC';

    public static string CreateLabel(string itemName) => $"[{itemName}]";

    public static string? Attach(string draft, string itemLabel)
    {
        var labelIndex = draft.IndexOf(itemLabel, StringComparison.Ordinal);
        return labelIndex < 0
            ? null
            : draft[..labelIndex] + Mark + draft[(labelIndex + itemLabel.Length)..];
    }

    public static string? Clean(string? text, bool hasItem)
    {
        if (ChatText.Clean(text) is not { } cleanText)
        {
            return null;
        }

        var markIndex = hasItem ? cleanText.IndexOf(Mark) : -1;
        var plainText = string.Concat(cleanText.Where((letter, index) => letter != Mark || index == markIndex)).Trim();
        return plainText.Length == 0 ? null : plainText;
    }
}
