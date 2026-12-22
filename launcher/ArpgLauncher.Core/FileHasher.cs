using System.Security.Cryptography;

namespace ArpgLauncher.Core;

public static class FileHasher
{
    public static async Task<bool> MatchesAsync(
        string filePath, long expectedSize, string expectedSha256, CancellationToken cancellationToken)
    {
        var file = new FileInfo(filePath);
        if (!file.Exists || file.Length != expectedSize)
        {
            return false;
        }

        await using var content = file.OpenRead();
        var hash = await SHA256.HashDataAsync(content, cancellationToken);
        return Convert.ToHexString(hash).Equals(expectedSha256, StringComparison.OrdinalIgnoreCase);
    }
}
