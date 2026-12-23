using System.Security.Claims;
using Arpg.Api.Security;
using Microsoft.AspNetCore.Mvc;

namespace Arpg.Api.Saves;

public static class SaveEndpoints
{
    private const long MaximumBatchBytes = 8 * 1024 * 1024;

    public static void MapSaves(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/saves", LoadAsync).RequireAuthorization();
        routes.MapPut("/saves", StoreAsync)
            .RequireAuthorization()
            .WithMetadata(new RequestSizeLimitAttribute(MaximumBatchBytes));
    }

    private static Task<AccountSnapshot> LoadAsync(
        ClaimsPrincipal user, SaveService saves, CancellationToken cancellationToken)
    {
        return saves.LoadAsync(user.GetAccountId(), cancellationToken);
    }

    private static async Task<IResult> StoreAsync(
        SaveBatch batch, ClaimsPrincipal user, SaveService saves, CancellationToken cancellationToken)
    {
        var result = await saves.StoreAsync(user.GetAccountId(), batch, cancellationToken);
        return result.Error?.ToProblem() ?? Results.Ok(result.Receipt);
    }
}
