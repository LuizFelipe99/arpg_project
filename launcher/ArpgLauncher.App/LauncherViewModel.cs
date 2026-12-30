using System.ComponentModel;
using System.IO;
using System.Net.Http;
using System.Runtime.CompilerServices;
using System.Text.Json;
using ArpgLauncher.Core;

namespace ArpgLauncher.App;

public sealed class LauncherViewModel(
    ReleaseClient releaseClient,
    GameInstallation installation,
    GameUpdater gameUpdater,
    LauncherSelfUpdater launcherUpdater) : INotifyPropertyChanged
{
    private const double BytesPerMegabyte = 1024d * 1024d;

    private bool _canPlay;

    public event PropertyChangedEventHandler? PropertyChanged;

    public string Status { get; private set => Change(ref field, value); } = "Procurando atualização...";

    public string DownloadDetails { get; private set => Change(ref field, value); } = string.Empty;

    public double Percentage { get; private set => Change(ref field, value); }

    public bool IsIndeterminate { get; private set => Change(ref field, value); } = true;

    public bool IsReady { get; private set => Change(ref field, value); }

    public string ActionText { get; private set => Change(ref field, value); } = "AGUARDE";

    public string InstalledVersion { get; private set => Change(ref field, value); } = string.Empty;

    public IReadOnlyList<string> Notes { get; private set => Change(ref field, value); } = [];

    public async Task<LauncherOutcome> InitializeAsync()
    {
        if (launcherUpdater.TryRemoveReplacedExecutable())
        {
            ExecutableIcon.Refresh(Environment.ProcessPath!);
        }

        installation.LoadInstalledManifest();
        ShowInstalledVersion();
        return await UpdateAsync();
    }

    public async Task<LauncherOutcome> PlayAsync()
    {
        var outcome = await UpdateAsync();
        if (outcome == LauncherOutcome.Restart || !_canPlay)
        {
            return outcome;
        }

        installation.StartGame();
        return LauncherOutcome.Close;
    }

    private async Task<LauncherOutcome> UpdateAsync()
    {
        ShowBusy();
        var progress = new Progress<UpdateProgress>(ShowProgress);
        try
        {
            var manifest = await releaseClient.FetchManifestAsync(CancellationToken.None);
            if (await launcherUpdater.TryUpdateAsync(manifest.Launcher, progress, CancellationToken.None))
            {
                return LauncherOutcome.Restart;
            }

            await gameUpdater.UpdateAsync(manifest, progress, CancellationToken.None);
            ShowInstalledVersion();
            ShowPlayable("Jogo atualizado.");
        }
        catch (Exception exception) when (exception is HttpRequestException or TaskCanceledException)
        {
            ShowOffline();
        }
        catch (Exception exception) when (IsInstallationFailure(exception))
        {
            ShowFailure(exception.Message);
        }

        return LauncherOutcome.StayOpen;
    }

    private static bool IsInstallationFailure(Exception exception)
    {
        return exception is UpdateException
            or IOException
            or InvalidDataException
            or JsonException
            or UnauthorizedAccessException;
    }

    private void ShowBusy()
    {
        _canPlay = false;
        IsReady = false;
        IsIndeterminate = true;
        ActionText = "AGUARDE";
        DownloadDetails = string.Empty;
    }

    private void ShowProgress(UpdateProgress progress)
    {
        if (IsReady)
        {
            return;
        }

        Status = progress.Status;
        IsIndeterminate = !progress.HasTotal;
        Percentage = progress.Percentage;
        DownloadDetails = progress.HasTotal
            ? $"{progress.ReceivedBytes / BytesPerMegabyte:0.0} de {progress.TotalBytes / BytesPerMegabyte:0.0} MB"
            : string.Empty;
    }

    private void ShowOffline()
    {
        if (!installation.IsPlayable)
        {
            ShowFailure("Sem conexão com o servidor de atualização.");
            return;
        }

        ShowPlayable("Sem conexão. Você pode jogar na versão instalada, mas ela pode ser antiga.");
    }

    private void ShowPlayable(string message)
    {
        _canPlay = true;
        ActionText = "JOGAR";
        ShowIdle(message, 100d);
    }

    private void ShowFailure(string message)
    {
        ActionText = "TENTAR DE NOVO";
        ShowIdle(message, 0d);
    }

    private void ShowIdle(string message, double percentage)
    {
        IsReady = true;
        IsIndeterminate = false;
        Percentage = percentage;
        DownloadDetails = string.Empty;
        Status = message;
    }

    private void ShowInstalledVersion()
    {
        var manifest = installation.InstalledManifest;
        InstalledVersion = manifest is null ? "Jogo não instalado" : $"Versão {manifest.Version}";
        Notes = manifest?.Notes ?? [];
    }

    private void Change<TValue>(ref TValue field, TValue value, [CallerMemberName] string? propertyName = null)
    {
        field = value;
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
