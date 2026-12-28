using System.Security.Claims;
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
        routes.MapPost("/chat", Send)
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

    private static IResult Send(ChatDraft draft, ClaimsPrincipal user, ChatHub hub)
    {
        if (ChatText.Clean(draft.Text) is not { } text)
        {
            return Results.Problem("A mensagem está vazia.", statusCode: StatusCodes.Status400BadRequest);
        }

        return hub.TrySend(user.GetAccountId(), user.GetAccountName(), text) is { } message
            ? Results.Ok(message)
            : Results.Problem(
                "Espere um pouco antes de mandar outra mensagem.", statusCode: StatusCodes.Status429TooManyRequests);
    }
}
