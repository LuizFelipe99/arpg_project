using System.IO;
using System.Net;
using System.Net.Http;
using System.Net.Http.Json;
using ArpgLauncher.Core;

namespace ArpgLauncher.Preview;

public sealed class PreviewServer(bool isDownloading) : HttpMessageHandler
{
    private const int PackageSize = 2_600_000;
    private const int SentSize = 1_700_000;
    private static readonly Uri PackageUrl = new("http://launcher.preview/game.zip");

    private static readonly string[] Notes =
    [
        "Resistências do herói, monstros com elemento e gemas defensivas",
        "Bases de classe com bônus sorteados livres e à venda para todos",
        "Pacto Eterno: as invocações ficam até morrer",
        "Contador de esqueletos, magos e arqueiros ao lado do herói",
        "Itens com bônus de invocação para o necromante",
        "Bônus dos itens com cinco tiers, limitados pelo nível do item",
        "Canal TRADE com espera de 30 segundos entre anúncios",
        "Quadro do amigo embaixo do seu durante a sala"
    ];

    protected override Task<HttpResponseMessage> SendAsync(
        HttpRequestMessage request, CancellationToken cancellationToken)
    {
        HttpContent content = request.RequestUri == PackageUrl
            ? new StreamContent(new StalledStream(SentSize))
            : JsonContent.Create(CreateManifest());
        return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK) { Content = content });
    }

    private ReleaseManifest CreateManifest()
    {
        var launcher = new LauncherRelease(new Version(0, 0, 1), PackageUrl, string.Empty, 0);
        var file = new ReleaseFile("ARPG Base.pck", string.Empty, PackageSize);
        var package = new ReleasePackage("game", PackageUrl, string.Empty, PackageSize, [file]);
        return new ReleaseManifest("0.1.90", Notes, launcher, isDownloading ? [package] : []);
    }
}
