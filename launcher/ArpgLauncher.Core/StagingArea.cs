using System.Security.Cryptography;
using System.Text;

namespace ArpgLauncher.Core;

public sealed class StagingArea(string directory)
{
    public void Prepare()
    {
        Clear();
        Directory.CreateDirectory(directory);
    }

    public void Clear()
    {
        if (Directory.Exists(directory))
        {
            Directory.Delete(directory, true);
        }
    }

    public string FindDownloadPath(Uri url)
    {
        return Path.Combine(directory, $"{CreateName(url.AbsoluteUri)}.download");
    }

    public string FindFilePath(string relativePath)
    {
        return Path.Combine(directory, CreateName(relativePath));
    }

    private static string CreateName(string source)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(source)));
    }
}
