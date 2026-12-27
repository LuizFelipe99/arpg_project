using System.Security.Claims;
using Arpg.Api.Accounts;
using Arpg.Api.Security;
using Microsoft.AspNetCore.Mvc;

namespace Arpg.Api.Sessions;

public static class SessionEndpoints
{
    public static void MapSessions(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/sessions", SignInAsync)
            .RequireRateLimiting(RequestRateLimit.CredentialPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(ServerLimits.CredentialRequestBytes));
        routes.MapDelete("/sessions/current", SignOutAsync).RequireAuthorization();
    }

    private static async Task<IResult> SignInAsync(
        Credentials credentials, AccountService accounts, CancellationToken cancellationToken)
    {
        var result = await accounts.SignInAsync(credentials, cancellationToken);
        return result.Error?.ToProblem() ?? Results.Ok(result.Response);
    }

    private static async Task<IResult> SignOutAsync(
        ClaimsPrincipal user, SessionService sessions, CancellationToken cancellationToken)
    {
        await sessions.CloseAsync(user.GetSessionId(), cancellationToken);
        return Results.NoContent();
    }
}
