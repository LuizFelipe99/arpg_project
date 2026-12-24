using System.Globalization;
using System.Text;

namespace ArpgBase.Core;

public static class SearchText
{
    private const int ShortestWordWithGender = 4;
    private static readonly char[] GenderEndings = ['a', 'o'];

    public static bool Matches(string text, string query)
    {
        var normalizedText = Normalize(text);
        return FindWords(query).All(queryWord => normalizedText.Contains(queryWord, StringComparison.Ordinal));
    }

    public static IEnumerable<string> FindWords(string query)
    {
        return Normalize(query)
            .Split(' ', StringSplitOptions.RemoveEmptyEntries)
            .Select(RemoveGenderEnding);
    }

    public static string Normalize(string text)
    {
        var lettersWithoutAccents = text
            .Normalize(NormalizationForm.FormD)
            .Where(character => CharUnicodeInfo.GetUnicodeCategory(character) != UnicodeCategory.NonSpacingMark)
            .ToArray();
        return new string(lettersWithoutAccents).Trim().ToLowerInvariant();
    }

    private static string RemoveGenderEnding(string word)
    {
        if (word.Length < ShortestWordWithGender || !GenderEndings.Contains(word[^1]))
        {
            return word;
        }

        return word[..^1];
    }
}
