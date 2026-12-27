using System.Globalization;
using System.Text.Json;

namespace ArpgBase.Core;

public static class Localization
{
    private const string EnglishTableName = "translations_en";

    private static readonly CultureInfo PortugueseCulture = CultureInfo.GetCultureInfo("pt-BR");
    private static readonly CultureInfo EnglishCulture = CultureInfo.GetCultureInfo("en-US");
    private static readonly Lazy<IReadOnlyDictionary<string, string>> EnglishTexts = new(LoadEnglishTexts);
    private static readonly Lazy<MessageMatcher> EnglishMessages = new(() => new MessageMatcher(EnglishTexts.Value));

    public static GameLanguage CurrentLanguage { get; private set; } = GameLanguage.Portuguese;

    public static bool IsTranslating => CurrentLanguage != GameLanguage.Portuguese;

    public static CultureInfo DisplayCulture => IsTranslating ? EnglishCulture : PortugueseCulture;

    public static void UseLanguage(GameLanguage language)
    {
        CurrentLanguage = language;
        CultureInfo.CurrentCulture = DisplayCulture;
    }

    public static string Localize(string text) => IsTranslating ? ToEnglish(text) : text;

    public static string Localize(LocalizedText text) => text.ToText();

    public static string Localizable(string text) => text;

    public static string LocalizeMessage(string message)
    {
        return IsTranslating ? EnglishMessages.Value.Translate(message) : message;
    }

    public static string ToEnglish(string text) => EnglishTexts.Value.GetValueOrDefault(text, text);

    private static IReadOnlyDictionary<string, string> LoadEnglishTexts()
    {
        var tableContent = GameTables.ReadText(EnglishTableName);
        return tableContent.Length == 0
            ? new Dictionary<string, string>()
            : JsonSerializer.Deserialize<Dictionary<string, string>>(tableContent)!;
    }
}
