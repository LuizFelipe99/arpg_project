namespace ArpgBase.Persistence;

public sealed class JsonCharacterRepository(string saveDirectory) : ICharacterRepository
{
    private const string SaveExtension = ".json";
    private const string BackupSuffix = ".backup";
    private const string ArchiveSuffix = "excluido";

    public IReadOnlyList<string> ListSlots()
    {
        if (!Directory.Exists(saveDirectory))
        {
            return [];
        }

        return Directory.EnumerateFiles(saveDirectory, $"*{SaveExtension}")
            .Select(path => Path.GetFileName(path)[..^SaveExtension.Length])
            .Where(slotName => !slotName.EndsWith(BackupSuffix, StringComparison.Ordinal))
            .OrderBy(slotName => File.GetCreationTimeUtc(GetSavePath(slotName)))
            .ToList();
    }

    public void Archive(string slotName)
    {
        File.Move(GetSavePath(slotName), $"{GetSavePath(slotName)}.{ArchiveSuffix}", true);
        File.Delete(GetBackupPath(slotName));
    }

    public CharacterSave? Find(string slotName)
    {
        return SafeJsonFile.Read<CharacterSave>(GetSavePath(slotName), GetBackupPath(slotName));
    }

    public void Store(string slotName, CharacterSave save)
    {
        SafeJsonFile.Write(GetSavePath(slotName), GetBackupPath(slotName), save);
    }

    private string GetSavePath(string slotName) => Path.Combine(saveDirectory, $"{slotName}{SaveExtension}");

    private string GetBackupPath(string slotName) => Path.Combine(saveDirectory, $"{slotName}{BackupSuffix}{SaveExtension}");
}
