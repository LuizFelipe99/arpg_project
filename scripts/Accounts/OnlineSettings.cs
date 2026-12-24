using System.Text.Json;
using ArpgBase.Core;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Accounts;

public static class OnlineSettings
{
    private static readonly string SettingsPath = ProjectSettings.GlobalizePath("user://online.json");
    private static readonly string BackupPath = ProjectSettings.GlobalizePath("user://online.backup.json");

    private static OnlineSettingsSave? _current;

    public static string ServerAddress => Current.ServerAddress ?? ReadDefaultServerAddress();
    public static string AccountName => Current.AccountName ?? string.Empty;
    public static string? Token => Current.Token;

    private static OnlineSettingsSave Current =>
        _current ??= SafeJsonFile.Read<OnlineSettingsSave>(SettingsPath, BackupPath) ?? new OnlineSettingsSave();

    public static void Remember(string serverAddress, string accountName, string? token)
    {
        Store(new OnlineSettingsSave(serverAddress, accountName, token));
    }

    public static void ForgetToken()
    {
        if (Token is not null)
        {
            Store(Current with { Token = null });
        }
    }

    private static void Store(OnlineSettingsSave settings)
    {
        _current = settings;
        try
        {
            SafeJsonFile.Write(SettingsPath, BackupPath, settings);
            File.Delete(BackupPath);
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            GameLog.ReportError($"Não foi possível lembrar a conta: {exception.Message}");
        }
    }

    private static string ReadDefaultServerAddress()
    {
        return JsonSerializer
            .Deserialize<OnlineDefaults>(GameTables.ReadText("online"), SafeJsonFile.SerializerOptions)!
            .ServerAddress;
    }

    private sealed record OnlineDefaults(string ServerAddress);

    private sealed record OnlineSettingsSave(
        string? ServerAddress = null, string? AccountName = null, string? Token = null);
}
