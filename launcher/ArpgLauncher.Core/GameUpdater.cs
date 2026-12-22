using System.IO.Compression;
using System.Security.Cryptography;
using System.Text;

namespace ArpgLauncher.Core;

public sealed class GameUpdater(ReleaseClient releaseClient, GameInstallation installation)
{
    public async Task UpdateAsync(
        ReleaseManifest manifest, IProgress<UpdateProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new UpdateProgress("Conferindo os arquivos..."));
        var outdatedPackages = await installation.FindOutdatedPackagesAsync(manifest, cancellationToken);
        if (outdatedPackages.Count == 0)
        {
            installation.Commit(manifest);
            return;
        }

        if (installation.IsGameRunning)
        {
            throw new UpdateException("Feche o jogo para instalar a versão nova.");
        }

        PrepareStagingDirectory();
        await DownloadPackagesAsync(manifest, outdatedPackages, progress, cancellationToken);
        progress.Report(new UpdateProgress("Instalando..."));
        foreach (var package in outdatedPackages)
        {
            await ExtractAsync(package, cancellationToken);
        }

        installation.MarkAsIncomplete();
        foreach (var file in outdatedPackages.SelectMany(package => package.Files))
        {
            Install(file);
        }

        installation.Commit(manifest);
        Directory.Delete(installation.StagingDirectory, true);
    }

    private void PrepareStagingDirectory()
    {
        if (Directory.Exists(installation.StagingDirectory))
        {
            Directory.Delete(installation.StagingDirectory, true);
        }

        Directory.CreateDirectory(installation.StagingDirectory);
    }

    private async Task DownloadPackagesAsync(
        ReleaseManifest manifest,
        IReadOnlyList<ReleasePackage> packages,
        IProgress<UpdateProgress> progress,
        CancellationToken cancellationToken)
    {
        var totalBytes = packages.Sum(package => package.Size);
        var receivedBytes = 0L;
        foreach (var package in packages)
        {
            await releaseClient.DownloadAsync(
                package.Url, FindArchivePath(package), package.Size, package.Sha256, ReportBytes, cancellationToken);
        }

        void ReportBytes(long byteCount)
        {
            receivedBytes += byteCount;
            progress.Report(new UpdateProgress($"Baixando a versão {manifest.Version}...", receivedBytes, totalBytes));
        }
    }

    private async Task ExtractAsync(ReleasePackage package, CancellationToken cancellationToken)
    {
        using var archive = ZipFile.OpenRead(FindArchivePath(package));
        foreach (var file in package.Files)
        {
            var stagedPath = FindStagedPath(file);
            var entry = archive.GetEntry(file.Path)
                ?? throw new UpdateException($"O pacote não tem o arquivo {file.Path}.");
            entry.ExtractToFile(stagedPath);
            if (!await FileHasher.MatchesAsync(stagedPath, file.Size, file.Sha256, cancellationToken))
            {
                throw new UpdateException($"O arquivo {file.Path} está corrompido no pacote.");
            }
        }
    }

    private void Install(ReleaseFile file)
    {
        var installedPath = installation.ResolveFile(file.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(installedPath)!);
        File.Move(FindStagedPath(file), installedPath, true);
    }

    private string FindArchivePath(ReleasePackage package)
    {
        return Path.Combine(installation.StagingDirectory, $"{package.Sha256}.zip");
    }

    private string FindStagedPath(ReleaseFile file)
    {
        var stagedName = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(file.Path)));
        return Path.Combine(installation.StagingDirectory, stagedName);
    }
}
