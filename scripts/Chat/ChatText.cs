using System.Globalization;
using System.Text;

namespace ArpgBase.Chat;

public static class ChatText
{
    public const int MaximumLength = 200;

    public static string? Clean(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return null;
        }

        var cleanText = new StringBuilder();
        foreach (var rune in text.EnumerateRunes())
        {
            if (cleanText.Length + rune.Utf16SequenceLength > MaximumLength)
            {
                break;
            }

            Append(cleanText, rune);
        }

        var result = cleanText.ToString().Trim();
        return result.Length == 0 ? null : result;
    }

    private static void Append(StringBuilder cleanText, Rune rune)
    {
        var category = Rune.GetUnicodeCategory(rune);
        if (category is UnicodeCategory.Format or UnicodeCategory.PrivateUse || rune == Rune.ReplacementChar)
        {
            return;
        }

        var isBreak = category is UnicodeCategory.Control
            or UnicodeCategory.LineSeparator
            or UnicodeCategory.ParagraphSeparator;
        cleanText.Append(isBreak ? " " : rune.ToString());
    }
}
