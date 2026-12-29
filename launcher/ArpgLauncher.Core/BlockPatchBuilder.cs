using System.IO.Compression;

namespace ArpgLauncher.Core;

public sealed class BlockPatchBuilder(ReleaseClient releaseClient, StagingArea staging)
{
    public async Task BuildAsync(BlockPatch patch, Action<long> reportBytes, CancellationToken cancellationToken)
    {
        await using var downloaded = File.Create(staging.FindDownloadPath(patch.DataUrl));
        foreach (var range in patch.Downloads)
        {
            downloaded.Position = range.Offset;
            await releaseClient.DownloadRangeAsync(patch.DataUrl, range, downloaded, reportBytes, cancellationToken);
        }

        using var installedFiles = new InstalledFileReader();
        foreach (var file in patch.Files)
        {
            await using var target = File.Create(staging.FindFilePath(file.Path));
            foreach (var block in file.Blocks)
            {
                await target.WriteAsync(ReadBlock(patch, block, downloaded, installedFiles), cancellationToken);
            }
        }
    }

    private static byte[] ReadBlock(
        BlockPatch patch, PackedBlock block, FileStream downloaded, InstalledFileReader installedFiles)
    {
        if (patch.InstalledBlocks.TryGetValue(block.Sha256, out var installedBlock))
        {
            return installedFiles.Read(installedBlock);
        }

        var packed = new byte[block.PackedSize];
        downloaded.Position = block.Offset;
        downloaded.ReadExactly(packed);
        var content = new byte[block.Size];
        using var unpacked = new ZLibStream(new MemoryStream(packed), CompressionMode.Decompress);
        unpacked.ReadExactly(content);
        return content;
    }
}
