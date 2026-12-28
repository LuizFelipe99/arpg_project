using System.Collections.Concurrent;
using System.Text.Json;
using ArpgBase.Chat;

namespace Arpg.Api.Chat;

public sealed class ChatHub
{
    private const int HistorySize = 50;

    private static readonly TimeSpan WaitDuration = TimeSpan.FromSeconds(7);

    private readonly TimeProvider _clock;
    private readonly Lock _gate = new();
    private readonly Queue<ChatMessage> _history = [];
    private readonly Queue<ChatMessage> _tradeHistory = [];
    private readonly ConcurrentDictionary<Guid, ChatPace> _paceByAccount = [];
    private readonly ConcurrentDictionary<Guid, ChatPace> _tradePaceByAccount = [];
    private readonly ConcurrentDictionary<Guid, bool> _waitingAccounts = [];

    private TaskCompletionSource _arrival = CreateArrival();
    private long _lastMessageId;

    public ChatHub(TimeProvider clock)
    {
        _clock = clock;
        _lastMessageId = clock.GetUtcNow().ToUnixTimeMilliseconds();
    }

    public ChatMessage? TrySend(
        Guid accountId, string sender, string text, JsonElement? item = null, bool isTrade = false)
    {
        if (!FindPace(accountId, isTrade).TrySend(_clock.GetUtcNow()))
        {
            return null;
        }

        return Publish(id => new ChatMessage(id, sender, text, item, IsTrade: isTrade));
    }

    public int CountWaitSeconds(Guid accountId, bool isTrade)
    {
        return ChatPace.CountSeconds(FindPace(accountId, isTrade).FindWait(_clock.GetUtcNow()));
    }

    public void AnnounceDrop(string finder, JsonElement item)
    {
        Publish(id => new ChatMessage(id, finder, ChatItemMark.Mark.ToString(), item, IsDrop: true));
    }

    private ChatPace FindPace(Guid accountId, bool isTrade)
    {
        return isTrade
            ? _tradePaceByAccount.GetOrAdd(accountId, _ => ChatPace.CreateForTrade())
            : _paceByAccount.GetOrAdd(accountId, _ => new ChatPace());
    }

    private ChatMessage Publish(Func<long, ChatMessage> createMessage)
    {
        lock (_gate)
        {
            var message = createMessage(++_lastMessageId);
            var history = message.IsTrade ? _tradeHistory : _history;
            history.Enqueue(message);
            if (history.Count > HistorySize)
            {
                history.Dequeue();
            }

            _arrival.SetResult();
            _arrival = CreateArrival();
            return message;
        }
    }

    public async Task<ChatPage> ReadAsync(Guid accountId, long? afterMessageId, CancellationToken cancellationToken)
    {
        var (page, arrival) = Read(afterMessageId);
        if (afterMessageId is null || page.Messages.Count > 0 || !_waitingAccounts.TryAdd(accountId, true))
        {
            return page;
        }

        try
        {
            await arrival.WaitAsync(WaitDuration, _clock, cancellationToken);
            return Read(afterMessageId).Page;
        }
        catch (Exception exception) when (exception is TimeoutException or OperationCanceledException)
        {
            return page;
        }
        finally
        {
            _waitingAccounts.TryRemove(accountId, out _);
        }
    }

    private (ChatPage Page, Task Arrival) Read(long? afterMessageId)
    {
        lock (_gate)
        {
            var messages = _history
                .Concat(_tradeHistory)
                .Where(message => message.Id > (afterMessageId ?? 0L))
                .OrderBy(message => message.Id)
                .ToList();
            return (new ChatPage(messages, _lastMessageId), _arrival.Task);
        }
    }

    private static TaskCompletionSource CreateArrival() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
