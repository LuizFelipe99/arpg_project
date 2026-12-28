using System.Diagnostics;
using System.Net;
using ArpgBase.Accounts;
using ArpgBase.Chat;
using Xunit;

namespace Arpg.Api.Tests;

public sealed class ChatTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    [Fact]
    public async Task TheChatNeedsASession()
    {
        var client = fixture.Application.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await client.GetAsync("/chat")).StatusCode);
    }

    [Fact]
    public async Task AMessageReachesWhoIsWaiting()
    {
        var (speaker, speakerName) = await EnterAsync();
        var (listener, _) = await EnterAsync();
        var start = await ReadAsync(listener, null);
        var clock = Stopwatch.StartNew();
        var waiting = ReadAsync(listener, start.LastMessageId);
        await Task.Delay(300);
        Assert.False(waiting.IsCompleted);

        Assert.NotNull((await speaker.SendChatAsync(new ChatDraft(" oi\ngente "))).Content);

        var page = await waiting;
        Assert.True(clock.Elapsed < TimeSpan.FromSeconds(5));
        var message = Assert.Single(page.Messages);
        Assert.Equal(speakerName, message.Sender);
        Assert.Equal("oi gente", message.Text);
        Assert.Equal(message.Id, page.LastMessageId);
        Assert.Contains((await ReadAsync(listener, null)).Messages, old => old.Id == message.Id);
    }

    [Fact]
    public async Task EmptyMessagesAndFloodsAreRefused()
    {
        var (speaker, _) = await EnterAsync();
        Assert.Equal(ApiFailureKind.Rejected, (await speaker.SendChatAsync(new ChatDraft("  "))).Failure!.Kind);
        for (var message = 0; message < ChatPace.MaximumMessages; message++)
        {
            Assert.NotNull((await speaker.SendChatAsync(new ChatDraft($"mensagem {message}"))).Content);
        }

        Assert.NotNull((await speaker.SendChatAsync(new ChatDraft("mais uma"))).Failure);
    }

    private static async Task<ChatPageDocument> ReadAsync(AccountApi api, long? afterMessageId)
    {
        return (await api.ReadChatAsync(afterMessageId, CancellationToken.None)).Content!;
    }

    private async Task<(AccountApi Api, string Name)> EnterAsync()
    {
        var api = new AccountApi(fixture.Application.CreateClient());
        var session = await api.RegisterAsync(new Credentials($"c_{Guid.NewGuid():N}"[..16], "senha-de-teste"));
        api.UseToken(session.Content!.Token);
        return (api, session.Content.Account.Name);
    }
}
