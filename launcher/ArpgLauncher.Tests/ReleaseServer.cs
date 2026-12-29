using System.Net;

namespace ArpgLauncher.Tests;

public sealed class ReleaseServer(PublishedRelease release, bool acceptsRanges = true) : HttpMessageHandler
{
    public long SentBytes { get; private set; }

    public List<string> RequestedFiles { get; } = [];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        var url = request.RequestUri!;
        RequestedFiles.Add(Path.GetFileName(url.LocalPath));
        if (!release.Assets.TryGetValue(url, out var content))
        {
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.NotFound));
        }

        var range = acceptsRanges ? request.Headers.Range?.Ranges.Single() : null;
        if (range is null)
        {
            return Task.FromResult(Send(HttpStatusCode.OK, content));
        }

        var part = content[(int)range.From!.Value..((int)range.To!.Value + 1)];
        return Task.FromResult(Send(HttpStatusCode.PartialContent, part));
    }

    private HttpResponseMessage Send(HttpStatusCode status, byte[] content)
    {
        SentBytes += content.Length;
        return new HttpResponseMessage(status) { Content = new ByteArrayContent(content) };
    }
}
