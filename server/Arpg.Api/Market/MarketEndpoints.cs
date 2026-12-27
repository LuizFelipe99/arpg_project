using System.Security.Claims;
using Arpg.Api.Security;
using ArpgBase.Items;

namespace Arpg.Api.Market;

public static class MarketEndpoints
{
    public static void MapMarket(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/market", SearchAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy);
        routes.MapGet("/market/own", ListOwnAsync)
            .RequireAuthorization()
            .RequireRateLimiting(RequestRateLimit.AccountPolicy);
    }

    private static async Task<IResult> SearchAsync(
        [AsParameters] MarketQuery query, ClaimsPrincipal user, MarketService market, CancellationToken cancellationToken)
    {
        string?[] texts = [query.Text, query.RarityId, query.ClassId, query.CurrencyId, .. query.Base ?? []];
        if (!texts.All(IsSearchable) || MarketFilter.Parse(query) is not { } filter)
        {
            return Results.Problem("O servidor não entendeu a busca.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok(await market.SearchAsync(user.GetAccountId(), query, filter, cancellationToken));
    }

    private static Task<OwnMarket> ListOwnAsync(
        ClaimsPrincipal user, MarketService market, CancellationToken cancellationToken)
    {
        return market.ListOwnAsync(user.GetAccountId(), cancellationToken);
    }

    private static bool IsSearchable(string? text)
    {
        return text is null || (text.Length <= MarketRules.MaximumSearchLength && !text.Any(char.IsControl));
    }
}
