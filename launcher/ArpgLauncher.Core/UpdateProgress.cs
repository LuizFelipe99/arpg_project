namespace ArpgLauncher.Core;

public sealed record UpdateProgress(string Status, long ReceivedBytes = 0, long TotalBytes = 0)
{
    public bool HasTotal => TotalBytes > 0;

    public double Percentage => HasTotal ? 100d * ReceivedBytes / TotalBytes : 0d;
}
