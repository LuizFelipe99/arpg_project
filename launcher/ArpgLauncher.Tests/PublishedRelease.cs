using System.IO.Compression;
using System.Security.Cryptography;
using System.Text.Json;
using ArpgLauncher.Core;

namespace ArpgLauncher.Tests;

public sealed class PublishedRelease
{
    private const string PackageName = "game";
    private readonly Dictionary<Uri, byte[]> _assets = [];

    public PublishedRelease(string version, IReadOnlyDictionary<string, byte[]> files, bool hasBlocks = true)
    {
        BaseUrl = new Uri($"http://launcher.test/{version}/");
        var described = files.Select(file => new ReleaseFile(file.Key, Hash(file.Value), file.Value.Length)).ToList();
        var archive = Publish("game.zip", CreateArchive(files));
        var package = new ReleasePackage(
            PackageName, archive.Url, archive.Sha256, archive.Size, described, hasBlocks ? PublishBlocks(files) : null);
        var launcher = new LauncherRelease(new Version(1, 0, 0), new Uri(BaseUrl, "launcher.exe"), string.Empty, 0);
        Manifest = new ReleaseManifest(version, [], launcher, [package]);
    }

    public ReleaseManifest Manifest { get; }

    public IReadOnlyDictionary<Uri, byte[]> Assets => _assets;

    private Uri BaseUrl { get; }

    private static string Hash(ReadOnlySpan<byte> content)
    {
        return Convert.ToHexStringLower(SHA256.HashData(content));
    }

    private static byte[] CreateArchive(IReadOnlyDictionary<string, byte[]> files)
    {
        var output = new MemoryStream();
        using (var archive = new ZipArchive(output, ZipArchiveMode.Create, true))
        {
            foreach (var (path, content) in files)
            {
                using var entry = archive.CreateEntry(path).Open();
                entry.Write(content);
            }
        }

        return output.ToArray();
    }

    private static byte[] Pack(ReadOnlySpan<byte> content)
    {
        var output = new MemoryStream();
        using (var packed = new ZLibStream(output, CompressionLevel.Optimal, true))
        {
            packed.Write(content);
        }

        return output.ToArray();
    }

    private ReleaseBlocks PublishBlocks(IReadOnlyDictionary<string, byte[]> files)
    {
        var data = new MemoryStream();
        var blockFiles = files.Select(file => new BlockFile(file.Key, WriteBlocks(file.Value, data))).ToList();
        var index = JsonSerializer.SerializeToUtf8Bytes(new BlockIndex(blockFiles), JsonSerializerOptions.Web);
        return new ReleaseBlocks(Publish("game.index.json", index), Publish("game.blocks", data.ToArray()));
    }

    private static List<PackedBlock> WriteBlocks(byte[] content, MemoryStream data)
    {
        var blocks = new List<PackedBlock>();
        foreach (var range in ContentSplitter.Split(content))
        {
            var block = content.AsSpan(range);
            var packed = Pack(block);
            blocks.Add(new PackedBlock(Hash(block), block.Length, data.Length, packed.Length));
            data.Write(packed);
        }

        return blocks;
    }

    private ReleaseAsset Publish(string name, byte[] content)
    {
        var url = new Uri(BaseUrl, name);
        _assets[url] = content;
        return new ReleaseAsset(url, Hash(content), content.Length);
    }
}
