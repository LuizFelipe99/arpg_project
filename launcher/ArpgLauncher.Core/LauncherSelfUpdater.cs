namespace ArpgLauncher.Core;

public sealed class LauncherSelfUpdater(ReleaseClient releaseClient, Version currentVersion, string executablePath)
{
    private string DownloadedPath => $"{executablePath}.new";

    private string ReplacedPath => $"{executablePath}.old";

    public bool TryRemoveReplacedExecutable()
    {
        if (!File.Exists(ReplacedPath))
        {
            return false;
        }

        try
        {
            File.Delete(ReplacedPath);
            return true;
        }
        catch (Exception exception) when (exception is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public async Task<bool> TryUpdateAsync(
        LauncherRelease release, IProgress<UpdateProgress> progress, CancellationToken cancellationToken)
    {
        if (release.Version <= currentVersion)
        {
            return false;
        }

        var receivedBytes = 0L;
        await releaseClient.DownloadAsync(
            release.Url, DownloadedPath, release.Size, release.Sha256, ReportBytes, cancellationToken);
        ReplaceExecutable();
        return true;

        void ReportBytes(long byteCount)
        {
            receivedBytes += byteCount;
            progress.Report(new UpdateProgress("Atualizando o launcher...", receivedBytes, release.Size));
        }
    }

    private void ReplaceExecutable()
    {
        File.Move(executablePath, ReplacedPath, true);
        try
        {
            File.Move(DownloadedPath, executablePath);
        }
        catch
        {
            File.Move(ReplacedPath, executablePath);
            throw;
        }
    }
}
