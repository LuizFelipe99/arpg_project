using System.IO.Compression;
using System.Net.Http.Headers;
using System.Text.Json;

namespace ArpgBase.Accounts;

public static class CompressedContent
{
    public const string Encoding = "gzip";

    private const int MinimumLength = 1024;

    public static HttpContent Create(object body, JsonSerializerOptions options, bool isCompressionAccepted)
    {
        var serializedBody = JsonSerializer.SerializeToUtf8Bytes(body, body.GetType(), options);
        var isCompressed = isCompressionAccepted && serializedBody.Length >= MinimumLength;
        var content = new ByteArrayContent(isCompressed ? Compress(serializedBody) : serializedBody);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        if (isCompressed)
        {
            content.Headers.ContentEncoding.Add(Encoding);
        }

        return content;
    }

    private static byte[] Compress(byte[] serializedBody)
    {
        using var output = new MemoryStream();
        using (var compressor = new GZipStream(output, CompressionLevel.Fastest))
        {
            compressor.Write(serializedBody);
        }

        return output.ToArray();
    }
}
