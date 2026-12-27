using System.Text.Json;
using System.Text.RegularExpressions;
using ArpgBase.Core;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed partial class LocalizationTests
{
    private static readonly Dictionary<string, string> EnglishTexts =
        JsonSerializer.Deserialize<Dictionary<string, string>>(GameTables.ReadText("translations_en"))!;

    [Fact]
    public void TranslationsKeepTheValuesOfTheOriginalText()
    {
        Assert.All(EnglishTexts, entry => Assert.Equal(FindValues(entry.Key), FindValues(entry.Value)));
    }

    [Fact]
    public void AServerMessageIsTranslatedWithItsValues()
    {
        var matcher = new MessageMatcher(EnglishTexts);

        Assert.Equal("Not enough gold: costs 1.250.", matcher.Translate("Falta ouro: custa 1.250."));
        Assert.Equal("Mensagem sem tradução", matcher.Translate("Mensagem sem tradução"));
    }

    private static List<string> FindValues(string text)
    {
        return ValuePattern().Matches(text).Select(match => match.Value).Distinct().Order().ToList();
    }

    [GeneratedRegex(@"\{\d+[^}]*\}")]
    private static partial Regex ValuePattern();
}
