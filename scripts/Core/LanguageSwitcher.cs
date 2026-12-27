using System.Text.Json;
using Godot;

namespace ArpgBase.Core;

public static class LanguageSwitcher
{
    private const string SceneTextsTableName = "translations_en_scenes";
    private const string EnglishLocale = "en";
    private const string PortugueseLocale = "pt_BR";

    private static Translation? _activeSceneTexts;

    public static void Apply()
    {
        Localization.UseLanguage(GameSettings.Language);
        ReplaceSceneTexts(Localization.IsTranslating ? _activeSceneTexts ?? LoadSceneTexts() : null);
        TranslationServer.SetLocale(Localization.IsTranslating ? EnglishLocale : PortugueseLocale);
    }

    private static void ReplaceSceneTexts(Translation? sceneTexts)
    {
        if (sceneTexts == _activeSceneTexts)
        {
            return;
        }

        if (_activeSceneTexts is not null)
        {
            TranslationServer.RemoveTranslation(_activeSceneTexts);
        }

        if (sceneTexts is not null)
        {
            TranslationServer.AddTranslation(sceneTexts);
        }

        _activeSceneTexts = sceneTexts;
    }

    private static Translation LoadSceneTexts()
    {
        var sceneTexts = new Translation { Locale = EnglishLocale };
        var translations = JsonSerializer.Deserialize<Dictionary<string, string>>(GameTables.ReadText(SceneTextsTableName))!;
        foreach (var (originalText, translatedText) in translations)
        {
            sceneTexts.AddMessage(originalText, translatedText);
        }

        return sceneTexts;
    }
}
