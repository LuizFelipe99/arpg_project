using System.Security.Claims;
using Arpg.Api.Security;
using Microsoft.AspNetCore.Mvc;

namespace Arpg.Api.Saves;

public static class SaveEndpoints
{
    private const long MaximumRequestBytes = 8 * 1024 * 1024;

    public static void MapSaves(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/saves", LoadAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy);
        routes.MapPost("/actions", RunAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(MaximumRequestBytes));
    }

    private static Task<AccountSnapshot> LoadAsync(
        ClaimsPrincipal user, SaveService saves, CancellationToken cancellationToken)
    {
        return saves.LoadAsync(user.GetAccountId(), cancellationToken);
    }

    private static async Task<IResult> RunAsync(
        ActionRequest request, ClaimsPrincipal user, SaveService saves, CancellationToken cancellationToken)
    {
        var result = await saves.RunAsync(user.GetAccountId(), request, cancellationToken);
        return result.Error?.ToProblem() ?? Results.Ok(result.Reply);
    }
}
