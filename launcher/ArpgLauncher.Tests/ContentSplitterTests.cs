using ArpgLauncher.Core;
using Xunit;

namespace ArpgLauncher.Tests;

public sealed class ContentSplitterTests
{
    private static readonly int[] PublishedBlockEnds =
        [41989, 73934, 88043, 108424, 123381, 148209, 179832, 242610, 280084, 397492, 400000];

    [Fact]
    public void CutsWhereThePublishScriptCuts()
    {
        var blocks = ContentSplitter.Split(SampleContent.Create(400_000, 20261229));

        Assert.Equal(PublishedBlockEnds, blocks.Select(block => block.End.Value));
    }
}
