using System.Diagnostics;
using System.Text.Json;

namespace ArpgLauncher.Core;

public sealed class GameInstallation(string rootDirectory)
{
    private const string ExecutableName = "ARPG Base";

    private string GameDirectory { get; } = Path.GetFullPath(Path.Combine(rootDirectory, "game"));

    private string InstalledManifestPath => Path.Combine(rootDirectory, "installed.json");

    public string StagingDirectory => Path.Combine(rootDirectory, "staging");

    public string ExecutablePath => Path.Combine(GameDirectory, $"{ExecutableName}.exe");

    public bool IsPlayable => File.Exists(ExecutablePath) && InstalledManifest is not null;

    public bool IsGameRunning => Process.GetProcessesByName(ExecutableName).Length > 0;

    public ReleaseManifest? InstalledManifest { get; private set; }

    public void LoadInstalledManifest()
    {
        if (!File.Exists(InstalledManifestPath))
        {
            return;
        }

        try
        {
            InstalledManifest = JsonSerializer.Deserialize<ReleaseManifest>(
                File.ReadAllText(InstalledManifestPath), JsonSerializerOptions.Web);
        }
        catch (JsonException)
        {
            InstalledManifest = null;
        }
    }

    public string ResolveFile(string relativePath)
    {
        var filePath = Path.GetFullPath(Path.Combine(GameDirectory, relativePath));
        return filePath.StartsWith(GameDirectory + Path.DirectorySeparatorChar, StringComparison.Ordinal)
            ? filePath
            : throw new UpdateException("A versão publicada tem um caminho de arquivo inválido.");
    }

    public async Task<IReadOnlyList<ReleasePackage>> FindOutdatedPackagesAsync(
        ReleaseManifest manifest, CancellationToken cancellationToken)
    {
        var outdatedPackages = new List<ReleasePackage>();
        foreach (var package in manifest.Packages)
        {
            if (!await IsInstalledAsync(package, cancellationToken))
            {
                outdatedPackages.Add(package);
            }
        }

        return outdatedPackages;
    }

    public void MarkAsIncomplete()
    {
        File.Delete(InstalledManifestPath);
    }

    public void Commit(ReleaseManifest manifest)
    {
        var currentPaths = manifest.Files.Select(file => file.Path).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var removedFiles = (InstalledManifest?.Files ?? []).Where(file => !currentPaths.Contains(file.Path));
        foreach (var file in removedFiles)
        {
            File.Delete(ResolveFile(file.Path));
        }

        Directory.CreateDirectory(rootDirectory);
        File.WriteAllText(InstalledManifestPath, JsonSerializer.Serialize(manifest, JsonSerializerOptions.Web));
        InstalledManifest = manifest;
    }

    public void StartGame()
    {
        using var process = Process.Start(new ProcessStartInfo(ExecutablePath) { WorkingDirectory = GameDirectory });
    }

    private async Task<bool> IsInstalledAsync(ReleasePackage package, CancellationToken cancellationToken)
    {
        foreach (var file in package.Files)
        {
            if (!await FileHasher.MatchesAsync(ResolveFile(file.Path), file.Size, file.Sha256, cancellationToken))
            {
                return false;
            }
        }

        return true;
    }
}
