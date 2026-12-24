using System.Buffers.Text;
using System.Security.Cryptography;
using System.Text;

namespace Arpg.Api.Sessions;

public static class SessionToken
{
    private const int TokenLength = 32;

    public static string Create() => Base64Url.EncodeToString(RandomNumberGenerator.GetBytes(TokenLength));

    public static byte[] Hash(string token) => SHA256.HashData(Encoding.UTF8.GetBytes(token));
}
