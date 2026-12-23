using FileAccess = Godot.FileAccess;

namespace ArpgBase.Core;

public static class GameTables
{
    public static string ReadText(string tableName)
    {
        return FileAccess.GetFileAsString($"res://data/{tableName}.json");
    }
}
