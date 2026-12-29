using ArpgLauncher.Core;
using Xunit;

namespace ArpgLauncher.Tests;

public sealed class GameUpdaterTests : IDisposable
{
    private const string ContentPath = "ARPG Base.pck";
    private const string AssemblyPath = "data/ArpgBase.dll";
    private const int ContentSize = 3_000_000;
    private readonly string _rootDirectory = Directory.CreateTempSubdirectory("launcher-tests").FullName;

    public void Dispose()
    {
        Directory.Delete(_rootDirectory, true);
    }

    [Fact]
    public async Task DownloadsEverythingOnFirstInstall()
    {
        var files = CreateFiles();

        await UpdateAsync(new PublishedRelease("1", files));

        AssertInstalled(files);
    }

    [Fact]
    public async Task DownloadsOnlyChangedBlocks()
    {
        await UpdateAsync(new PublishedRelease("1", CreateFiles()));
        var changedFiles = CreateFiles();
        changedFiles[ContentPath] = InsertInMiddle(changedFiles[ContentPath], SampleContent.Create(5_000, 99));

        var server = await UpdateAsync(new PublishedRelease("2", changedFiles));

        AssertInstalled(changedFiles);
        Assert.True(server.SentBytes < ContentSize / 4, $"Baixou {server.SentBytes} bytes.");
        Assert.DoesNotContain("game.zip", server.RequestedFiles);
    }

    [Fact]
    public async Task DownloadsNothingWhenFilesAreCurrent()
    {
        var release = new PublishedRelease("1", CreateFiles());
        await UpdateAsync(release);

        var server = await UpdateAsync(release);

        Assert.Empty(server.RequestedFiles);
    }

    [Theory]
    [InlineData(true, false)]
    [InlineData(false, true)]
    public async Task UsesFullPackageWhenBlocksAreUnavailable(bool hasBlocks, bool acceptsRanges)
    {
        await UpdateAsync(new PublishedRelease("1", CreateFiles()));
        var changedFiles = CreateFiles();
        changedFiles[AssemblyPath] = SampleContent.Create(60_000, 7);

        var server = await UpdateAsync(new PublishedRelease("2", changedFiles, hasBlocks), acceptsRanges);

        AssertInstalled(changedFiles);
        Assert.Contains("game.zip", server.RequestedFiles);
    }

    [Fact]
    public async Task RepairsDamagedFile()
    {
        var files = CreateFiles();
        var release = new PublishedRelease("1", files);
        await UpdateAsync(release);
        File.WriteAllText(Path.Combine(_rootDirectory, "game", ContentPath), "estragado");

        await UpdateAsync(release);

        AssertInstalled(files);
    }

    private static Dictionary<string, byte[]> CreateFiles()
    {
        return new Dictionary<string, byte[]>
        {
            [ContentPath] = SampleContent.Create(ContentSize, 1),
            [AssemblyPath] = SampleContent.Create(60_000, 2)
        };
    }

    private static byte[] InsertInMiddle(byte[] content, byte[] inserted)
    {
        var middle = content.Length / 2;
        return [.. content[..middle], .. inserted, .. content[middle..]];
    }

    private async Task<ReleaseServer> UpdateAsync(PublishedRelease release, bool acceptsRanges = true)
    {
        var server = new ReleaseServer(release, acceptsRanges);
        using var httpClient = new HttpClient(server);
        var installation = new GameInstallation(_rootDirectory);
        installation.LoadInstalledManifest();
        var releaseClient = new ReleaseClient(httpClient, new Uri("http://launcher.test/manifest.json"));
        await new GameUpdater(releaseClient, installation).UpdateAsync(
            release.Manifest, new Progress<UpdateProgress>(), CancellationToken.None);
        return server;
    }

    private void AssertInstalled(Dictionary<string, byte[]> files)
    {
        foreach (var (path, content) in files)
        {
            Assert.Equal(content, File.ReadAllBytes(Path.Combine(_rootDirectory, "game", path)));
        }
    }
}
