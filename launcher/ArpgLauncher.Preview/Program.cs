using System.IO;
using System.Net.Http;
using System.Text.Json;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Windows.Threading;
using ArpgLauncher.App;
using ArpgLauncher.Core;

namespace ArpgLauncher.Preview;

public static class Program
{
    private const double StandardDpi = 96d;
    private static readonly TimeSpan LoadingTime = TimeSpan.FromSeconds(3);

    [STAThread]
    public static void Main(string[] arguments)
    {
        var outputDirectory = Directory.CreateDirectory(arguments[0]).FullName;
        var application = new Application { ShutdownMode = ShutdownMode.OnExplicitShutdown };
        Capture(false, Path.Combine(outputDirectory, "pronto.png"));
        Capture(true, Path.Combine(outputDirectory, "baixando.png"));
        application.Shutdown();
    }

    private static void Capture(bool isDownloading, string outputPath)
    {
        var window = new MainWindow(CreateViewModel(isDownloading));
        window.MinWidth = window.Width;
        window.MinHeight = window.Height;
        window.Show();
        WaitForLoading();
        var content = (FrameworkElement)window.Content;
        var picture = new RenderTargetBitmap(
            (int)content.ActualWidth, (int)content.ActualHeight, StandardDpi, StandardDpi, PixelFormats.Pbgra32);
        picture.Render(content);
        var encoder = new PngBitmapEncoder();
        encoder.Frames.Add(BitmapFrame.Create(picture));
        using var output = File.Create(outputPath);
        encoder.Save(output);
        window.Close();
    }

    private static LauncherViewModel CreateViewModel(bool isDownloading)
    {
        var rootDirectory = Directory.CreateTempSubdirectory("launcher-preview").FullName;
        var server = new HttpClient(new PreviewServer(isDownloading));
        var releaseClient = new ReleaseClient(server, new Uri("http://launcher.preview/manifest.json"));
        var installation = new GameInstallation(rootDirectory);
        var executablePath = Path.Combine(rootDirectory, "launcher.exe");
        WriteInstalledManifest(releaseClient, rootDirectory);
        return new LauncherViewModel(
            releaseClient,
            installation,
            new GameUpdater(releaseClient, installation),
            new LauncherSelfUpdater(releaseClient, new Version(1, 0, 0), executablePath));
    }

    private static void WriteInstalledManifest(ReleaseClient releaseClient, string rootDirectory)
    {
        var manifest = Task.Run(() => releaseClient.FetchManifestAsync(CancellationToken.None)).Result;
        var installed = manifest with { Version = "0.1.89", Packages = [] };
        File.WriteAllText(
            Path.Combine(rootDirectory, "installed.json"), JsonSerializer.Serialize(installed, JsonSerializerOptions.Web));
    }

    private static void WaitForLoading()
    {
        var frame = new DispatcherFrame();
        var timer = new DispatcherTimer { Interval = LoadingTime };
        timer.Tick += (_, _) => frame.Continue = false;
        timer.Start();
        Dispatcher.PushFrame(frame);
        timer.Stop();
    }
}
