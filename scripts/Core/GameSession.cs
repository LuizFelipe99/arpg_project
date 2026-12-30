using ArpgBase.Accounts;
using ArpgBase.Interface;
using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Core;

public static class GameSession
{
    public const string LoginScenePath = "res://scenes/Login.tscn";
    public const string GameScenePath = "res://scenes/Main.tscn";
    public const string CharacterSelectionScenePath = "res://scenes/CharacterSelection.tscn";

    private static readonly ISaveStore OfflineSaves = new FileSaveStore(
        ProjectSettings.GlobalizePath("user://characters"), ProjectSettings.GlobalizePath("user://account"));

    private static OnlineLink? _link;

    public static string SlotName { get; set; } = "hero";
    public static string? LoginNotice { get; private set; }

    public static ISaveStore Saves => _link?.Saves ?? OfflineSaves;
    public static bool IsOnline => _link is not null;
    public static OnlineLink? Link => _link;
    public static string? AccountName => _link?.AccountName;

    public static void OpenScene(SceneTree tree, string scenePath)
    {
        LanguageSwitcher.Apply();
        LoadingScreen.Open(tree, scenePath);
    }

    public static void PlayOffline(SceneTree tree)
    {
        LoginNotice = null;
        OpenScene(tree, CharacterSelectionScenePath);
    }

    public static void PlayOnline(SceneTree tree, OnlineLink link)
    {
        LoginNotice = null;
        _link = link;
        link.SessionLost += message => ReturnToLogin(tree, message);
        tree.Root.AddChild(link);
        OpenScene(tree, CharacterSelectionScenePath);
    }

    public static async Task SwitchAccountAsync(SceneTree tree)
    {
        if (_link is { } link)
        {
            await link.SignOutAsync();
            if (link != _link)
            {
                return;
            }

            if (link.WouldLoseChanges)
            {
                return;
            }
        }

        ReturnToLogin(tree, null);
    }

    public static void Quit(SceneTree tree)
    {
        if (_link is { } link)
        {
            link.RequestQuit();
            return;
        }

        tree.Quit();
    }

    private static void ReturnToLogin(SceneTree tree, string? notice)
    {
        if (IsOnline)
        {
            OnlineSettings.ForgetToken();
        }

        LoginNotice = notice;
        OpenScene(tree, LoginScenePath);
        _link?.Close();
        _link = null;
    }
}
