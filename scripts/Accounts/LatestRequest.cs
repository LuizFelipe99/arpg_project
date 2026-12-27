namespace ArpgBase.Accounts;

public sealed class LatestRequest
{
    private CancellationTokenSource? _cancellation;

    public async Task<TResult?> RunAsync<TResult>(Func<CancellationToken, Task<TResult>> send)
        where TResult : class
    {
        _cancellation?.Cancel();
        var cancellation = new CancellationTokenSource();
        _cancellation = cancellation;
        var result = await send(cancellation.Token);
        return cancellation == _cancellation ? result : null;
    }
}
