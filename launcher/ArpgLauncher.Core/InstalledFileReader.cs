namespace ArpgLauncher.Core;

public sealed class InstalledFileReader : IDisposable
{
    private readonly Dictionary<string, FileStream> _openFiles = [];

    public byte[] Read(InstalledBlock block)
    {
        var content = new byte[block.Size];
        var file = Open(block.FilePath);
        file.Position = block.Offset;
        file.ReadExactly(content);
        return content;
    }

    public void Dispose()
    {
        foreach (var file in _openFiles.Values)
        {
            file.Dispose();
        }
    }

    private FileStream Open(string filePath)
    {
        if (_openFiles.TryGetValue(filePath, out var openFile))
        {
            return openFile;
        }

        return _openFiles[filePath] = File.OpenRead(filePath);
    }
}
