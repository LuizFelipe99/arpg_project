namespace ArpgLauncher.Core;

public sealed record BlockPatch(
    Uri DataUrl,
    IReadOnlyList<BlockFile> Files,
    IReadOnlyDictionary<string, InstalledBlock> InstalledBlocks,
    IReadOnlyList<DownloadRange> Downloads)
{
    public long DownloadSize => Downloads.Sum(download => download.Size);
}

public sealed record InstalledBlock(string FilePath, long Offset, int Size);

public sealed record DownloadRange(long Offset, long End)
{
    public long Size => End - Offset;
}
