using System.Security.Claims;
using Arpg.Api.Security;
using Microsoft.AspNetCore.Mvc;

namespace Arpg.Api.Accounts;

public static class AccountEndpoints
{
    public static void MapAccounts(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/accounts", RegisterAsync)
            .RequireRateLimiting(RequestRateLimit.CredentialPolicy)
            .WithMetadata(new RequestSizeLimitAttribute(ServerLimits.CredentialRequestBytes));
        routes.MapGet("/accounts/me", DescribeCurrent).RequireAuthorization();
    }

    private static async Task<IResult> RegisterAsync(
        Credentials credentials, AccountService accounts, CancellationToken cancellationToken)
    {
        var result = await accounts.RegisterAsync(credentials, cancellationToken);
        return result.Error?.ToProblem() ?? Results.Created("/accounts/me", result.Response);
    }

    private static AccountResponse DescribeCurrent(ClaimsPrincipal user)
    {
        return new AccountResponse(user.GetAccountId(), user.GetAccountName());
    }
}
