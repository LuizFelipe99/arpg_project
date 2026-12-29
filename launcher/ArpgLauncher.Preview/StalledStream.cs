using System.IO;

namespace ArpgLauncher.Preview;

public sealed class StalledStream(int availableBytes) : MemoryStream(new byte[availableBytes])
{
    public override async ValueTask<int> ReadAsync(Memory<byte> buffer, CancellationToken cancellationToken = default)
    {
        if (Position == Length)
        {
            await Task.Delay(Timeout.Infinite, cancellationToken);
        }

        return await base.ReadAsync(buffer, cancellationToken);
    }
}
