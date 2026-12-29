using System.Security.Cryptography;

namespace ArpgLauncher.Core;

public sealed class BlockPatchPlanner(ReleaseClient releaseClient, GameInstallation installation)
{
    private const long MaximumWastedBytes = 128 * 1024;

    public async Task<BlockPatch?> TryPlanAsync(
        ReleaseBlocks? blocks, IReadOnlyList<ReleaseFile> outdatedFiles, CancellationToken cancellationToken)
    {
        if (blocks is null)
        {
            return null;
        }

        var index = await releaseClient.FetchBlockIndexAsync(blocks.Index, cancellationToken);
        var outdatedPaths = outdatedFiles.Select(file => file.Path).ToHashSet();
        var files = index.Files.Where(file => outdatedPaths.Contains(file.Path)).ToList();
        if (files.Count != outdatedPaths.Count)
        {
            return null;
        }

        var installedBlocks = await Task.Run(() => FindInstalledBlocks(files), cancellationToken);
        return new BlockPatch(blocks.Data.Url, files, installedBlocks, MergeMissing(files, installedBlocks));
    }

    private Dictionary<string, InstalledBlock> FindInstalledBlocks(IReadOnlyList<BlockFile> files)
    {
        var installedBlocks = new Dictionary<string, InstalledBlock>(StringComparer.OrdinalIgnoreCase);
        foreach (var filePath in files.Select(file => installation.ResolveFile(file.Path)).Where(File.Exists))
        {
            var content = File.ReadAllBytes(filePath);
            foreach (var range in ContentSplitter.Split(content))
            {
                var (offset, size) = range.GetOffsetAndLength(content.Length);
                var hash = Convert.ToHexString(SHA256.HashData(content.AsSpan(offset, size)));
                installedBlocks.TryAdd(hash, new InstalledBlock(filePath, offset, size));
            }
        }

        return installedBlocks;
    }

    private static List<DownloadRange> MergeMissing(
        IReadOnlyList<BlockFile> files, Dictionary<string, InstalledBlock> installedBlocks)
    {
        var missingBlocks = files
            .SelectMany(file => file.Blocks)
            .Where(block => !installedBlocks.ContainsKey(block.Sha256))
            .OrderBy(block => block.Offset);
        var downloads = new List<DownloadRange>();
        foreach (var block in missingBlocks)
        {
            if (downloads.Count > 0 && block.Offset - downloads[^1].End <= MaximumWastedBytes)
            {
                downloads[^1] = downloads[^1] with { End = block.End };
                continue;
            }

            downloads.Add(new DownloadRange(block.Offset, block.End));
        }

        return downloads;
    }
}
