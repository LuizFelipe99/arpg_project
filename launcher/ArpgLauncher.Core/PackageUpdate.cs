namespace ArpgLauncher.Core;

public sealed record PackageUpdate(ReleasePackage Package, IReadOnlyList<ReleaseFile> OutdatedFiles, BlockPatch? Patch)
{
    public long DownloadSize => Patch?.DownloadSize ?? Package.Size;
}
