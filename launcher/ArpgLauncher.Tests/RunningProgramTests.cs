using System.ComponentModel;
using System.Diagnostics;
using ArpgLauncher.Core;
using Xunit;

namespace ArpgLauncher.Tests;

public sealed class RunningProgramTests : IDisposable
{
    private static readonly string ExecutableName = OperatingSystem.IsWindows() ? "ARPG Base.exe" : "ARPG Base";
    private static readonly TimeSpan OpeningTimeout = TimeSpan.FromSeconds(20);

    private readonly string _rootDirectory = Directory.CreateTempSubdirectory("launcher-tests").FullName;
    private readonly string _gamePath;
    private readonly string _renamedLauncherPath;
    private Process? _process;

    public RunningProgramTests()
    {
        _gamePath = Path.Combine(_rootDirectory, "game", ExecutableName);
        _renamedLauncherPath = Path.Combine(_rootDirectory, "desktop", ExecutableName);
    }

    public void Dispose()
    {
        _process?.Kill();
        _process?.WaitForExit();
        _process?.Dispose();
        Directory.Delete(_rootDirectory, true);
    }

    [Fact]
    public void FindsGameOpenedFromInstallation()
    {
        Open(_gamePath);

        Assert.True(RunningProgram.IsOpen(_gamePath));
    }

    [Fact]
    public void IgnoresLauncherWithSameName()
    {
        Open(_renamedLauncherPath);

        Assert.True(RunningProgram.IsOpen(_renamedLauncherPath));
        Assert.False(RunningProgram.IsOpen(_gamePath));
    }

    private void Open(string executablePath)
    {
        var (sourcePath, arguments) = OperatingSystem.IsWindows()
            ? (Path.Combine(Environment.SystemDirectory, "PING.EXE"), "-n 60 127.0.0.1")
            : ("/bin/sleep", "60");
        Directory.CreateDirectory(Path.GetDirectoryName(executablePath)!);
        File.Copy(sourcePath, executablePath);
        var start = new ProcessStartInfo(executablePath, arguments) { CreateNoWindow = true };
        _process = Process.Start(start)!;
        Assert.True(SpinWait.SpinUntil(() => HasOpened(_process), OpeningTimeout));
    }

    private static bool HasOpened(Process process)
    {
        try
        {
            process.Refresh();
            return process.MainModule?.FileName is not null;
        }
        catch (Win32Exception)
        {
            return false;
        }
    }
}
