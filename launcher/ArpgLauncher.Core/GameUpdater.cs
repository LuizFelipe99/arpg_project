namespace ArpgLauncher.Core;

public sealed class GameUpdater(ReleaseClient releaseClient, GameInstallation installation)
{
    private readonly StagingArea _staging = new(installation.StagingDirectory);
    private readonly BlockPatchPlanner _patchPlanner = new(releaseClient, installation);

    public async Task UpdateAsync(
        ReleaseManifest manifest, IProgress<UpdateProgress> progress, CancellationToken cancellationToken)
    {
        progress.Report(new UpdateProgress("Conferindo os arquivos..."));
        var updates = await PlanUpdatesAsync(manifest, cancellationToken);
        if (updates.Count == 0)
        {
            installation.Commit(manifest);
            return;
        }

        if (installation.IsGameRunning)
        {
            throw new UpdateException("Feche o jogo para instalar a versão nova.");
        }

        _staging.Prepare();
        await StageAsync(manifest, updates, progress, cancellationToken);
        progress.Report(new UpdateProgress("Instalando..."));
        installation.MarkAsIncomplete();
        foreach (var file in updates.SelectMany(update => update.OutdatedFiles))
        {
            Install(file);
        }

        installation.Commit(manifest);
        _staging.Clear();
    }

    private async Task<IReadOnlyList<PackageUpdate>> PlanUpdatesAsync(
        ReleaseManifest manifest, CancellationToken cancellationToken)
    {
        var updates = new List<PackageUpdate>();
        foreach (var package in manifest.Packages)
        {
            var outdatedFiles = await installation.FindOutdatedFilesAsync(package, cancellationToken);
            if (outdatedFiles.Count == 0)
            {
                continue;
            }

            var patch = await _patchPlanner.TryPlanAsync(package.Blocks, outdatedFiles, cancellationToken);
            updates.Add(new PackageUpdate(package, outdatedFiles, patch));
        }

        return updates;
    }

    private async Task StageAsync(
        ReleaseManifest manifest,
        IReadOnlyList<PackageUpdate> updates,
        IProgress<UpdateProgress> progress,
        CancellationToken cancellationToken)
    {
        var stager = new PackageStager(releaseClient, _staging);
        var tracker = new DownloadTracker($"Baixando a versão {manifest.Version}...", progress);
        tracker.Expect(updates.Sum(update => update.DownloadSize));
        foreach (var update in updates)
        {
            await stager.StageAsync(update, tracker, cancellationToken);
        }
    }

    private void Install(ReleaseFile file)
    {
        var installedPath = installation.ResolveFile(file.Path);
        Directory.CreateDirectory(Path.GetDirectoryName(installedPath)!);
        File.Move(_staging.FindFilePath(file.Path), installedPath, true);
    }
}
