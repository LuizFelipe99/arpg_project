using System.Security.Claims;
using System.Text.Json;
using Arpg.Api.Security;
using ArpgBase.Chat;

namespace Arpg.Api.Chat;

public static class ChatEndpoints
{
    public static void MapChat(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/chat", ReadAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy);
        routes.MapPost("/chat", SendAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy);
    }

    private static async Task<ChatPage> ReadAsync(
        long? after,
        ClaimsPrincipal user,
        ChatHub hub,
        IHostApplicationLifetime lifetime,
        CancellationToken cancellationToken)
    {
        using var cancellation = CancellationTokenSource.CreateLinkedTokenSource(
            cancellationToken, lifetime.ApplicationStopping);
        return await hub.ReadAsync(user.GetAccountId(), after, cancellation.Token);
    }

    private static async Task<IResult> SendAsync(
        ChatDraft draft,
        ClaimsPrincipal user,
        ChatHub hub,
        ChatItemFinder itemFinder,
        CancellationToken cancellationToken)
    {
        JsonElement? item = null;
        if (draft is { CharacterId: { } characterId, ItemId: { } itemId })
        {
            item = await itemFinder.FindAsync(user.GetAccountId(), characterId, itemId, cancellationToken);
            if (item is null)
            {
                return ChatError.UnknownItem.ToProblem();
            }
        }

        if (ChatItemMark.Clean(draft.Text, item is not null) is not { } text)
        {
            return ChatError.EmptyMessage.ToProblem();
        }

        return hub.TrySend(user.GetAccountId(), user.GetAccountName(), text, item, draft.IsTrade) is { } message
            ? Results.Ok(message)
            : ChatError.TooManyMessages.ToProblem(hub.CountWaitSeconds(user.GetAccountId(), draft.IsTrade));
    }
}
