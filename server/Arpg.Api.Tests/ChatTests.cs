using System.Diagnostics;
using System.Net;
using ArpgBase.Accounts;
using ArpgBase.Actions;
using ArpgBase.Authority;
using ArpgBase.Chat;
using ArpgBase.Core;
using ArpgBase.Items;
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

    [Fact]
    public async Task TradeHasItsOwnChannelAndALongerWait()
    {
        var (speaker, _) = await EnterAsync();

        var message = (await speaker.SendChatAsync(new ChatDraft("vendo machado", IsTrade: true))).Content!;
        var failure = (await speaker.SendChatAsync(new ChatDraft("vendo elmo", IsTrade: true))).Failure!;
        var globalMessage = (await speaker.SendChatAsync(new ChatDraft("oi"))).Content!;

        Assert.True(message.IsTrade);
        Assert.InRange(failure.WaitSeconds, 1, (int)ChatPace.TradeInterval.TotalSeconds);
        Assert.False(globalMessage.IsTrade);
        var history = (await ReadAsync(speaker, null)).Messages;
        Assert.Contains(history, old => old.Id == message.Id && old.IsTrade);
    }

    [Fact]
    public async Task OnlyAnItemThatThePlayerCarriesCanBeShown()
    {
        var owner = await MarketPlayer.EnterAsync(fixture, "Dona", 0);
        var stranger = await MarketPlayer.EnterAsync(fixture, "Estranha", 0);
        var item = await owner.EarnItemAsync();

        var shown = (await owner.ShowInChatAsync($"olha {ChatItemMark.Mark}", item.Id)).Content!;
        var refused = await stranger.ShowInChatAsync($"olha {ChatItemMark.Mark}", item.Id);

        Assert.Equal($"olha {ChatItemMark.Mark}", shown.Text);
        var shownItem = OnlineItems.Read(shown.Item!.Value, new GameCatalog())!;
        Assert.Equal(ItemFingerprint.Create(item), ItemFingerprint.Create(shownItem));
        Assert.NotNull(refused.Failure);
    }

    [Fact]
    public async Task AUniqueDropIsAnnouncedOnceToEveryone()
    {
        var hunter = await MarketPlayer.EnterAsync(fixture, "Dona", 0);
        var (listener, _) = await EnterAsync();
        var start = await ReadAsync(listener, null);
        var victory = new BossLoot(new LootPlace("act1_map4", "normal", 8), "ember_devourer");
        var request = hunter.PrepareRequest(new CollectLoot(Enumerable.Repeat<LootSource>(victory, 60).ToList()));

        var outcome = await hunter.SendAsync(request);
        await hunter.SendRawAsync(request);

        var expectedIds = new DropHerald(new GameCatalog()).FindAnnouncedItems(outcome).Select(item => item.Id).ToList();
        var announcements = (await ReadAsync(listener, start.LastMessageId)).Messages;
        Assert.NotEmpty(expectedIds);
        Assert.All(announcements, message => Assert.True(message.IsDrop));
        Assert.All(announcements, message => Assert.StartsWith("Dona (m_", message.Sender));
        Assert.Equal(
            expectedIds,
            announcements.Select(message => OnlineItems.Read(message.Item!.Value, new GameCatalog())!.Id));
    }

    [Fact]
    public async Task ATextWithoutAnItemLosesTheMark()
    {
        var (speaker, _) = await EnterAsync();

        var message = (await speaker.SendChatAsync(new ChatDraft($"olha {ChatItemMark.Mark}"))).Content!;

        Assert.Equal("olha", message.Text);
        Assert.Null(message.Item);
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
