using System.Diagnostics;
using System.IO;
using System.Net.Http;
using System.Windows;
using ArpgLauncher.Core;

namespace ArpgLauncher.App;

public partial class App : Application
{
    private const string InstanceName = "ArpgLauncher.SingleInstance";
    private const string InstallationFolderName = "ARPG Base";
    private static readonly TimeSpan ConnectionTimeout = TimeSpan.FromSeconds(15);
    private static readonly TimeSpan RestartWait = TimeSpan.FromSeconds(5);
    private static readonly Uri ManifestUrl =
        new("https://github.com/LuizFelipe99/arpg_project/releases/latest/download/manifest.json");

    private Mutex? _instance;

    protected override void OnStartup(StartupEventArgs startup)
    {
        base.OnStartup(startup);
        _instance = new Mutex(false, InstanceName);
        if (!TryOwnInstance(_instance))
        {
            Shutdown();
            return;
        }

        MainWindow = new MainWindow(CreateViewModel());
        MainWindow.Show();
    }

    public static void Restart()
    {
        using var process = Process.Start(new ProcessStartInfo(Environment.ProcessPath!));
        Current.Shutdown();
    }

    private static bool TryOwnInstance(Mutex instance)
    {
        try
        {
            return instance.WaitOne(RestartWait);
        }
        catch (AbandonedMutexException)
        {
            return true;
        }
    }

    private static HttpClient CreateHttpClient()
    {
        var connection = new SocketsHttpHandler { ConnectTimeout = ConnectionTimeout };
        return new HttpClient(connection) { Timeout = Timeout.InfiniteTimeSpan };
    }

    private static LauncherViewModel CreateViewModel()
    {
        var localDataDirectory = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var installation = new GameInstallation(Path.Combine(localDataDirectory, InstallationFolderName));
        var releaseClient = new ReleaseClient(CreateHttpClient(), ManifestUrl);
        var launcherVersion = typeof(App).Assembly.GetName().Version!;
        return new LauncherViewModel(
            releaseClient,
            installation,
            new GameUpdater(releaseClient, installation),
            new LauncherSelfUpdater(releaseClient, launcherVersion, Environment.ProcessPath!));
    }
}
