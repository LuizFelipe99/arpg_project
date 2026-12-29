using System.IO.Compression;

namespace ArpgLauncher.Core;

public sealed class PackageStager(ReleaseClient releaseClient, StagingArea staging)
{
    private readonly BlockPatchBuilder _patchBuilder = new(releaseClient, staging);

    public async Task StageAsync(PackageUpdate update, DownloadTracker tracker, CancellationToken cancellationToken)
    {
        if (await TryStagePatchAsync(update, tracker, cancellationToken))
        {
            return;
        }

        await StageArchiveAsync(update, tracker, cancellationToken);
    }

    private async Task<bool> TryStagePatchAsync(
        PackageUpdate update, DownloadTracker tracker, CancellationToken cancellationToken)
    {
        if (update.Patch is null)
        {
            return false;
        }

        try
        {
            await _patchBuilder.BuildAsync(update.Patch, tracker.Receive, cancellationToken);
            await VerifyAsync(update.OutdatedFiles, cancellationToken);
            return true;
        }
        catch (Exception exception) when (exception is UpdateException or InvalidDataException or EndOfStreamException)
        {
            tracker.Expect(update.Package.Size);
            return false;
        }
    }

    private async Task StageArchiveAsync(
        PackageUpdate update, DownloadTracker tracker, CancellationToken cancellationToken)
    {
        var package = update.Package;
        var archivePath = staging.FindDownloadPath(package.Url);
        await releaseClient.DownloadAsync(
            package.Url, archivePath, package.Size, package.Sha256, tracker.Receive, cancellationToken);
        using var archive = ZipFile.OpenRead(archivePath);
        foreach (var file in update.OutdatedFiles)
        {
            var entry = archive.GetEntry(file.Path)
                ?? throw new UpdateException($"O pacote não tem o arquivo {file.Path}.");
            entry.ExtractToFile(staging.FindFilePath(file.Path), true);
        }

        await VerifyAsync(update.OutdatedFiles, cancellationToken);
    }

    private async Task VerifyAsync(IReadOnlyList<ReleaseFile> files, CancellationToken cancellationToken)
    {
        foreach (var file in files)
        {
            var stagedPath = staging.FindFilePath(file.Path);
            if (!await FileHasher.MatchesAsync(stagedPath, file.Size, file.Sha256, cancellationToken))
            {
                throw new UpdateException($"O arquivo {file.Path} está corrompido no pacote.");
            }
        }
    }
}
