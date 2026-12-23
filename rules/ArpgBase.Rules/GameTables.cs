namespace ArpgBase.Core;

public static class GameTables
{
    private static readonly string TablesDirectory = Path.Combine(AppContext.BaseDirectory, "data");

    public static string ReadText(string tableName)
    {
        var tablePath = Path.Combine(TablesDirectory, $"{tableName}.json");
        return File.Exists(tablePath) ? File.ReadAllText(tablePath) : string.Empty;
    }
}
