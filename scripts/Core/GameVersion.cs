using Godot;

namespace ArpgBase.Core;

public static class GameVersion
{
    private const string SettingName = "application/config/version";

    public static string Describe()
    {
        var version = ProjectSettings.GetSetting(SettingName, string.Empty).AsString();
        return string.IsNullOrEmpty(version) ? Localize("Versão de desenvolvimento") : Localize($"Versão {version}");
    }
}
