using ArpgBase.Audio;
using ArpgBase.Interface;
using ArpgBase.Items;
using ArpgBase.Mobile;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Core;

public static class GameSettings
{
    private static readonly string SettingsPath = ProjectSettings.GlobalizePath("user://settings.json");
    private static readonly string BackupPath = ProjectSettings.GlobalizePath("user://settings.backup.json");

    private static SettingsSave? _current;

    public static event Action? LootFilterChanged;
    public static event Action? SpellBrightnessChanged;
    public static event Action? QuestDisplayChanged;
    public static event Action? VisualsChanged;

    public static float Volume => Current.Volume;
    public static float MusicVolume => Current.MusicVolume;
    public static float EffectsVolume => Current.EffectsVolume;
    public static bool IsFullscreen => Current.IsFullscreen;
    public static bool ShowsHealthBar => Current.ShowsHealthBar;
    public static bool ShowsManaBar => Current.ShowsManaBar;
    public static bool ShowsWeather => Current.ShowsWeather;
    public static bool ReducesFlashes => Current.ReducesFlashes;
    public static bool EnhancesVisuals => Current.EnhancesVisuals;
    public static float SpellBrightness => Current.SpellBrightness;
    public static bool ShowsFrameRate => Current.ShowsFrameRate;
    public static bool AbbreviatesDamage => Current.AbbreviatesDamage;
    public static bool ShowsStory => Current.ShowsStory;
    public static bool ShowsQuests => Current.ShowsQuests;
    public static GameLanguage Language => Current.Language;
    public static float CameraZoom => Current.CameraZoom;
    public static LeftClickAction LeftClickAction => Current.LeftClickAction;
    public static float InterfaceSize => Current.InterfaceSize;
    public static string? CursorId => Current.CursorId;
    public static ChatPlacement? ChatPlacement => Current.ChatPlacement;
    public static float AreaMapOpacity => Current.AreaMapOpacity;
    public static float MinimapZoom => Current.MinimapZoom;
    public static float AreaMapZoom => Current.AreaMapZoom;
    public static LootFilterRules LootFilter => Current.LootFilter ?? LootFilterRules.ShowEverything;

    private static SettingsSave Current =>
        _current ??= SafeJsonFile.Read<SettingsSave>(SettingsPath, BackupPath) ?? CreateDefaults();

    public static void Apply()
    {
        MobilePlatform.Configure();
        LanguageSwitcher.Apply();
        ApplyVolume();
        InterfaceScale.Attach(((SceneTree)Engine.GetMainLoop()).Root);
        MouseCursor.Attach(((SceneTree)Engine.GetMainLoop()).Root);
        Callable.From(ApplyWindowMode).CallDeferred();
    }

    public static float GetVolume(AudioChannel channel)
    {
        return channel switch
        {
            AudioChannel.Music => MusicVolume,
            AudioChannel.Effects => EffectsVolume,
            _ => Volume
        };
    }

    public static void ChangeVolume(AudioChannel channel, float volume)
    {
        var clampedVolume = Mathf.Clamp(volume, 0f, 1f);
        _current = channel switch
        {
            AudioChannel.Music => Current with { MusicVolume = clampedVolume },
            AudioChannel.Effects => Current with { EffectsVolume = clampedVolume },
            _ => Current with { Volume = clampedVolume }
        };
        ApplyVolume();
    }

    public static void ChangeWindowMode(bool isFullscreen)
    {
        _current = Current with { IsFullscreen = isFullscreen };
        ApplyWindowMode();
        Save();
    }

    public static void ChangeHealthBar(bool showsHealthBar)
    {
        _current = Current with { ShowsHealthBar = showsHealthBar };
        Save();
    }

    public static void ChangeManaBar(bool showsManaBar)
    {
        _current = Current with { ShowsManaBar = showsManaBar };
        Save();
    }

    public static void ChangeWeather(bool showsWeather)
    {
        _current = Current with { ShowsWeather = showsWeather };
        Save();
    }

    public static void ChangeFlashReduction(bool reducesFlashes)
    {
        _current = Current with { ReducesFlashes = reducesFlashes };
        Save();
        VisualsChanged?.Invoke();
    }

    public static void ChangeVisuals(bool enhancesVisuals)
    {
        _current = Current with { EnhancesVisuals = enhancesVisuals };
        Save();
        VisualsChanged?.Invoke();
    }

    public static void ChangeSpellBrightness(float spellBrightness)
    {
        _current = Current with { SpellBrightness = Mathf.Clamp(spellBrightness, 0f, 1f) };
        SpellBrightnessChanged?.Invoke();
    }

    public static void ChangeFrameRateDisplay(bool showsFrameRate)
    {
        _current = Current with { ShowsFrameRate = showsFrameRate };
        Save();
    }

    public static void ChangeDamageAbbreviation(bool abbreviatesDamage)
    {
        _current = Current with { AbbreviatesDamage = abbreviatesDamage };
        Save();
    }

    public static void ChangeStoryDisplay(bool showsStory)
    {
        _current = Current with { ShowsStory = showsStory };
        Save();
    }

    public static void ChangeQuestDisplay(bool showsQuests)
    {
        _current = Current with { ShowsQuests = showsQuests };
        Save();
        QuestDisplayChanged?.Invoke();
    }

    public static void ChangeLanguage(GameLanguage language)
    {
        _current = Current with { Language = language };
        Save();
    }

    public static void ChangeCameraZoom(float cameraZoom)
    {
        _current = Current with { CameraZoom = cameraZoom };
        Save();
    }

    public static void ChangeInterfaceSize(float interfaceSize)
    {
        _current = Current with { InterfaceSize = interfaceSize };
        InterfaceScale.Apply();
        Save();
    }

    public static void ChangeCursor(string cursorId)
    {
        _current = Current with { CursorId = cursorId };
        MouseCursor.Restore();
        Save();
    }

    public static void ChangeChatPlacement(ChatPlacement? chatPlacement)
    {
        _current = Current with { ChatPlacement = chatPlacement };
        Save();
    }

    public static void ChangeLeftClickAction(LeftClickAction leftClickAction)
    {
        _current = Current with { LeftClickAction = leftClickAction };
        Save();
    }

    public static void ChangeAreaMapOpacity(float areaMapOpacity)
    {
        _current = Current with { AreaMapOpacity = Mathf.Clamp(areaMapOpacity, 0.2f, 1f) };
    }

    public static void ChangeMapZoom(bool isAreaMap, float zoom)
    {
        _current = isAreaMap ? Current with { AreaMapZoom = zoom } : Current with { MinimapZoom = zoom };
        Save();
    }

    public static void ChangeLootFilter(LootFilterRules lootFilter)
    {
        _current = Current with { LootFilter = lootFilter };
        LootFilterChanged?.Invoke();
    }

    public static void Save()
    {
        try
        {
            SafeJsonFile.Write(SettingsPath, BackupPath, Current);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GD.PushError($"Não foi possível salvar as opções: {exception.Message}");
        }
    }

    private static void ApplyVolume()
    {
        foreach (var channel in Enum.GetValues<AudioChannel>())
        {
            AudioBuses.SetVolume(channel, GetVolume(channel));
        }
    }

    private static SettingsSave CreateDefaults() => new(ShowsWeather: !MobilePlatform.IsActive);

    private static void ApplyWindowMode()
    {
        if (MobilePlatform.IsActive)
        {
            return;
        }

        var isWindowFullscreen = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
        if (isWindowFullscreen == IsFullscreen)
        {
            return;
        }

        DisplayServer.WindowSetMode(
            IsFullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    private sealed record SettingsSave(
        float Volume = 0.8f,
        bool IsFullscreen = false,
        bool ShowsHealthBar = true,
        bool ShowsManaBar = false,
        bool ShowsWeather = true,
        LootFilterRules? LootFilter = null,
        bool ReducesFlashes = true,
        float CameraZoom = 1f,
        LeftClickAction LeftClickAction = LeftClickAction.Attack,
        float AreaMapOpacity = 0.6f,
        float MinimapZoom = 1f,
        float AreaMapZoom = 1f,
        float MusicVolume = 0.6f,
        float EffectsVolume = 0.8f,
        bool ShowsFrameRate = false,
        float SpellBrightness = 1f,
        bool ShowsStory = true,
        float InterfaceSize = InterfaceScale.Compact,
        bool ShowsQuests = true,
        GameLanguage Language = GameLanguage.Portuguese,
        bool AbbreviatesDamage = true,
        ChatPlacement? ChatPlacement = null,
        string? CursorId = null,
        bool EnhancesVisuals = true);
}
