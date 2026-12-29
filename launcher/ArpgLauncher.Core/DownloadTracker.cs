namespace ArpgLauncher.Core;

public sealed class DownloadTracker(string status, IProgress<UpdateProgress> progress)
{
    private long _receivedBytes;
    private long _expectedBytes;

    public void Expect(long byteCount)
    {
        _expectedBytes += byteCount;
    }

    public void Receive(long byteCount)
    {
        _receivedBytes += byteCount;
        progress.Report(new UpdateProgress(status, _receivedBytes, _expectedBytes));
    }
}
