using ArpgBase.Chat;
using Xunit;

namespace ArpgBase.Rules.Tests;

public sealed class ChatTests
{
    private static readonly DateTimeOffset Start = new(2026, 1, 1, 0, 0, 0, TimeSpan.Zero);

    [Theory]
    [InlineData("  oi, tudo bem?  ", "oi, tudo bem?")]
    [InlineData("linha 1\nlinha 2", "linha 1 linha 2")]
    [InlineData("a\u202Eb\u200Bc", "abc")]
    [InlineData("[b]ação[/b] 😀", "[b]ação[/b] 😀")]
    public void TextIsCleaned(string text, string expected)
    {
        Assert.Equal(expected, ChatText.Clean(text));
    }

    [Theory]
    [InlineData("")]
    [InlineData("  \n ")]
    [InlineData("\u200B\u202E")]
    public void EmptyTextIsNotAMessage(string text)
    {
        Assert.Null(ChatText.Clean(text));
    }

    [Fact]
    public void LongTextIsCutWithoutBreakingACharacter()
    {
        var text = ChatText.Clean(new string('a', ChatText.MaximumLength - 1) + "😀");

        Assert.Equal(new string('a', ChatText.MaximumLength - 1), text);
    }

    [Fact]
    public void AFloodIsStoppedAndThePaceComesBack()
    {
        var pace = new ChatPace();
        for (var message = 0; message < ChatPace.MaximumMessages; message++)
        {
            Assert.True(pace.TrySend(Start));
        }

        Assert.False(pace.TrySend(Start.AddSeconds(1)));
        Assert.True(pace.TrySend(Start + ChatPace.Window));
    }
}
