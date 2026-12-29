using System.Buffers.Binary;
using System.Security.Cryptography;

namespace ArpgLauncher.Core;

public static class ContentSplitter
{
    private const int HashWindow = 64;
    private const int MinimumBlock = 8 * 1024;
    private const int MaximumBlock = 256 * 1024;
    private const ulong BoundaryMask = ((1UL << 15) - 1) << 49;
    private static readonly ulong[] Gear = CreateGear();

    public static IEnumerable<Range> Split(ReadOnlyMemory<byte> content)
    {
        var start = 0;
        while (start < content.Length)
        {
            var end = FindBlockEnd(content.Span, start);
            yield return start..end;
            start = end;
        }
    }

    private static int FindBlockEnd(ReadOnlySpan<byte> content, int start)
    {
        var limit = Math.Min(start + MaximumBlock, content.Length);
        var firstBoundary = start + MinimumBlock;
        if (firstBoundary >= limit)
        {
            return limit;
        }

        var rollingHash = 0UL;
        for (var position = firstBoundary - HashWindow; position < limit; position++)
        {
            rollingHash = unchecked((rollingHash << 1) + Gear[content[position]]);
            if (position >= firstBoundary && (rollingHash & BoundaryMask) == 0)
            {
                return position + 1;
            }
        }

        return limit;
    }

    private static ulong[] CreateGear()
    {
        return Enumerable.Range(0, 256)
            .Select(value => BinaryPrimitives.ReadUInt64LittleEndian(SHA256.HashData([(byte)value])))
            .ToArray();
    }
}
