using ArpgBase.Persistence;
using Godot;

namespace ArpgBase.Core;

public static class GameSession
{
    public const string GameScenePath = "res://scenes/Main.tscn";
    public const string CharacterSelectionScenePath = "res://scenes/CharacterSelection.tscn";

    public static string SlotName { get; set; } = "hero";

    public static string AccountDirectory => ProjectSettings.GlobalizePath("user://account");

    public static ICharacterRepository CreateRepository()
    {
        return new JsonCharacterRepository(ProjectSettings.GlobalizePath("user://characters"));
    }
}
