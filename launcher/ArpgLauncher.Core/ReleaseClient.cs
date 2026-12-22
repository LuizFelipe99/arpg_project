using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ArpgLauncher.Core;

public sealed class ReleaseClient(HttpClient httpClient, Uri manifestUrl)
{
    private const int CopyBufferSize = 128 * 1024;
    private static readonly TimeSpan ManifestTimeout = TimeSpan.FromSeconds(20);

    public async Task<ReleaseManifest> FetchManifestAsync(CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(ManifestTimeout);
        using var request = new HttpRequestMessage(HttpMethod.Get, manifestUrl);
        request.Headers.CacheControl = new CacheControlHeaderValue { NoCache = true };
        using var response = await httpClient.SendAsync(request, timeout.Token);
        if (response.StatusCode == HttpStatusCode.NotFound)
        {
            throw new UpdateException("Nenhuma versão do jogo foi publicada ainda.");
        }

        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ReleaseManifest>(JsonSerializerOptions.Web, timeout.Token)
            ?? throw new UpdateException("A lista de arquivos da versão está vazia.");
    }

    public async Task DownloadAsync(
        Uri url, string destinationPath, long size, string sha256, Action<long> reportBytes, CancellationToken cancellationToken)
    {
        using var response = await httpClient.GetAsync(url, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
        response.EnsureSuccessStatusCode();
        await using (var source = await response.Content.ReadAsStreamAsync(cancellationToken))
        await using (var destination = File.Create(destinationPath))
        {
            await CopyAsync(source, destination, reportBytes, cancellationToken);
        }

        if (await FileHasher.MatchesAsync(destinationPath, size, sha256, cancellationToken))
        {
            return;
        }

        File.Delete(destinationPath);
        throw new UpdateException("Um arquivo chegou incompleto. Tente de novo.");
    }

    private static async Task CopyAsync(
        Stream source, Stream destination, Action<long> reportBytes, CancellationToken cancellationToken)
    {
        var buffer = new byte[CopyBufferSize];
        int byteCount;
        while ((byteCount = await source.ReadAsync(buffer, cancellationToken)) > 0)
        {
            await destination.WriteAsync(buffer.AsMemory(0, byteCount), cancellationToken);
            reportBytes(byteCount);
        }
    }
}
