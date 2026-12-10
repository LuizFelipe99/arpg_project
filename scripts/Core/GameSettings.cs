using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Core;

public static class GameSettings
{
    private const int MasterBusIndex = 0;

    private static readonly string SettingsPath = ProjectSettings.GlobalizePath("user://settings.json");
    private static readonly string BackupPath = ProjectSettings.GlobalizePath("user://settings.backup.json");

    private static SettingsSave? _current;

    public static float Volume => Current.Volume;
    public static bool IsFullscreen => Current.IsFullscreen;

    private static SettingsSave Current =>
        _current ??= SafeJsonFile.Read<SettingsSave>(SettingsPath, BackupPath) ?? new SettingsSave();

    public static void Apply()
    {
        ApplyVolume();
        Callable.From(ApplyWindowMode).CallDeferred();
    }

    public static void ChangeVolume(float volume)
    {
        _current = Current with { Volume = Mathf.Clamp(volume, 0f, 1f) };
        ApplyVolume();
    }

    public static void ChangeWindowMode(bool isFullscreen)
    {
        _current = Current with { IsFullscreen = isFullscreen };
        ApplyWindowMode();
        Save();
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
        AudioServer.SetBusVolumeLinear(MasterBusIndex, Volume);
    }

    private static void ApplyWindowMode()
    {
        var isWindowFullscreen = DisplayServer.WindowGetMode() == DisplayServer.WindowMode.Fullscreen;
        if (isWindowFullscreen == IsFullscreen)
        {
            return;
        }

        DisplayServer.WindowSetMode(
            IsFullscreen ? DisplayServer.WindowMode.Fullscreen : DisplayServer.WindowMode.Windowed);
    }

    private sealed record SettingsSave(float Volume = 0.8f, bool IsFullscreen = false);
}
