namespace ArpgBase.Accounts;

public sealed class GlobalChat(AccountApi api)
{
    private const ConfigureAwaitOptions QuietWait =
        ConfigureAwaitOptions.ContinueOnCapturedContext | ConfigureAwaitOptions.SuppressThrowing;

    private static readonly TimeSpan PauseBetweenReads = TimeSpan.FromSeconds(0.3);
    private static readonly TimeSpan PauseAfterFailure = TimeSpan.FromSeconds(4);

    public event Action<ChatMessageDocument, bool>? MessageReceived;

    public Task<ApiResult<ChatMessageDocument>> SendAsync(string text) => api.SendChatAsync(new ChatDraft(text));

    public async Task ListenAsync(CancellationToken cancellationToken)
    {
        long? lastMessageId = null;
        while (!cancellationToken.IsCancellationRequested)
        {
            var result = await api.ReadChatAsync(lastMessageId, cancellationToken);
            if (cancellationToken.IsCancellationRequested
                || result.Failure is { Kind: not ApiFailureKind.Unreachable })
            {
                return;
            }

            if (result.Content is { } page)
            {
                Deliver(page, isHistory: lastMessageId is null);
                lastMessageId = page.LastMessageId;
            }

            var pause = result.Content is null ? PauseAfterFailure : PauseBetweenReads;
            await Task.Delay(pause, cancellationToken).ConfigureAwait(QuietWait);
        }
    }

    private void Deliver(ChatPageDocument page, bool isHistory)
    {
        foreach (var message in page.Messages)
        {
            MessageReceived?.Invoke(message, isHistory);
        }
    }
}
