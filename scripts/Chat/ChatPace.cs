namespace ArpgBase.Chat;

public sealed class ChatPace(int messageLimit, TimeSpan window)
{
    public const int MaximumMessages = 5;

    public static readonly TimeSpan Window = TimeSpan.FromSeconds(6);
    public static readonly TimeSpan TradeInterval = TimeSpan.FromSeconds(30);

    private readonly Queue<DateTimeOffset> _sentTimes = [];
    private readonly Lock _gate = new();

    public ChatPace() : this(MaximumMessages, Window)
    {
    }

    public static ChatPace CreateForTrade() => new(1, TradeInterval);

    public static int CountSeconds(TimeSpan wait) => (int)Math.Ceiling(Math.Max(0d, wait.TotalSeconds));

    public TimeSpan FindWait(DateTimeOffset now)
    {
        lock (_gate)
        {
            ForgetOldMessages(now);
            return _sentTimes.Count < messageLimit ? TimeSpan.Zero : _sentTimes.Peek() + window - now;
        }
    }

    public bool TrySend(DateTimeOffset now)
    {
        lock (_gate)
        {
            ForgetOldMessages(now);
            if (_sentTimes.Count >= messageLimit)
            {
                return false;
            }

            _sentTimes.Enqueue(now);
            return true;
        }
    }

    private void ForgetOldMessages(DateTimeOffset now)
    {
        while (_sentTimes.TryPeek(out var oldest) && now - oldest >= window)
        {
            _sentTimes.Dequeue();
        }
    }
}
