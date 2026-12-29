namespace ArpgLauncher.Core;

public sealed record ReleaseManifest(
    string Version,
    IReadOnlyList<string> Notes,
    LauncherRelease Launcher,
    IReadOnlyList<ReleasePackage> Packages)
{
    public IEnumerable<ReleaseFile> Files => Packages.SelectMany(package => package.Files);
}

public sealed record ReleasePackage(
    string Name,
    Uri Url,
    string Sha256,
    long Size,
    IReadOnlyList<ReleaseFile> Files,
    ReleaseBlocks? Blocks = null);

public sealed record ReleaseBlocks(ReleaseAsset Index, ReleaseAsset Data);

public sealed record ReleaseAsset(Uri Url, string Sha256, long Size);

public sealed record ReleaseFile(string Path, string Sha256, long Size);

public sealed record LauncherRelease(Version Version, Uri Url, string Sha256, long Size);
