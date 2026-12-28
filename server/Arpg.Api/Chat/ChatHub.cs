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
    private readonly ConcurrentDictionary<Guid, ChatPace> _paceByAccount = [];
    private readonly ConcurrentDictionary<Guid, bool> _waitingAccounts = [];

    private TaskCompletionSource _arrival = CreateArrival();
    private long _lastMessageId;

    public ChatHub(TimeProvider clock)
    {
        _clock = clock;
        _lastMessageId = clock.GetUtcNow().ToUnixTimeMilliseconds();
    }

    public ChatMessage? TrySend(Guid accountId, string sender, string text, JsonElement? item = null)
    {
        if (!_paceByAccount.GetOrAdd(accountId, _ => new ChatPace()).TrySend(_clock.GetUtcNow()))
        {
            return null;
        }

        return Publish(sender, text, item, isDrop: false);
    }

    public void AnnounceDrop(string finder, JsonElement item)
    {
        Publish(finder, ChatItemMark.Mark.ToString(), item, isDrop: true);
    }

    private ChatMessage Publish(string sender, string text, JsonElement? item, bool isDrop)
    {
        lock (_gate)
        {
            var message = new ChatMessage(++_lastMessageId, sender, text, item, isDrop);
            _history.Enqueue(message);
            if (_history.Count > HistorySize)
            {
                _history.Dequeue();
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
            var messages = _history.Where(message => message.Id > (afterMessageId ?? 0L)).ToList();
            return (new ChatPage(messages, _lastMessageId), _arrival.Task);
        }
    }

    private static TaskCompletionSource CreateArrival() => new(TaskCreationOptions.RunContinuationsAsynchronously);
}
