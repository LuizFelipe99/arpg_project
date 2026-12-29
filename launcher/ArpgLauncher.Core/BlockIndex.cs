namespace ArpgLauncher.Core;

public sealed record BlockIndex(IReadOnlyList<BlockFile> Files);

public sealed record BlockFile(string Path, IReadOnlyList<PackedBlock> Blocks);

public sealed record PackedBlock(string Sha256, int Size, long Offset, int PackedSize)
{
    public long End => Offset + PackedSize;
}
