using System.Text.Json;
using System.Text.Json.Serialization;
using ArpgBase.Core;

namespace ArpgBase.Persistence;

public static class SafeJsonFile
{
    public static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web)
    {
        WriteIndented = true,
        Converters = { new JsonStringEnumConverter() }
    };

    public static readonly JsonSerializerOptions CompactOptions = new(SerializerOptions) { WriteIndented = false };

    public static TContent? Read<TContent>(string path, string backupPath)
        where TContent : class
    {
        return ReadSingle<TContent>(path) ?? ReadSingle<TContent>(backupPath);
    }

    public static void Write<TContent>(string path, string backupPath, TContent content)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temporaryPath = $"{path}.tmp";
        File.WriteAllText(temporaryPath, JsonSerializer.Serialize(content, SerializerOptions));
        if (!File.Exists(path))
        {
            File.Move(temporaryPath, path);
            return;
        }

        File.Replace(temporaryPath, path, backupPath);
    }

    private static TContent? ReadSingle<TContent>(string path)
        where TContent : class
    {
        if (!File.Exists(path))
        {
            return null;
        }

        try
        {
            return JsonSerializer.Deserialize<TContent>(File.ReadAllText(path), SerializerOptions);
        }
        catch (JsonException exception)
        {
            GameLog.Warn($"Save corrompido em {path}: {exception.Message}");
            return null;
        }
    }
}
