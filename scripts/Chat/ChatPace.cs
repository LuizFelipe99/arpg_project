namespace ArpgBase.Chat;

public sealed class ChatPace
{
    public const int MaximumMessages = 5;

    public static readonly TimeSpan Window = TimeSpan.FromSeconds(6);

    private readonly Queue<DateTimeOffset> _sentTimes = [];
    private readonly Lock _gate = new();

    public bool TrySend(DateTimeOffset now)
    {
        lock (_gate)
        {
            while (_sentTimes.TryPeek(out var oldest) && now - oldest >= Window)
            {
                _sentTimes.Dequeue();
            }

            if (_sentTimes.Count >= MaximumMessages)
            {
                return false;
            }

            _sentTimes.Enqueue(now);
            return true;
        }
    }
}
