using System.Security.Claims;
using Arpg.Api.Security;
using ArpgBase.Items;

namespace Arpg.Api.Market;

public static class MarketEndpoints
{
    public static void MapMarket(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/market", SearchAsync).RequireAuthorization();
        routes.MapGet("/market/own", ListOwnAsync).RequireAuthorization();
    }

    private static async Task<IResult> SearchAsync(
        [AsParameters] MarketQuery query, ClaimsPrincipal user, MarketService market, CancellationToken cancellationToken)
    {
        if (!IsSearchable(query.Text) || !IsSearchable(query.RarityId))
        {
            return Results.Problem("O servidor não entendeu a busca.", statusCode: StatusCodes.Status400BadRequest);
        }

        return Results.Ok(await market.SearchAsync(user.GetAccountId(), query, cancellationToken));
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
