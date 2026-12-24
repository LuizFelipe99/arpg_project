using System.Security.Claims;
using Arpg.Api.Security;

namespace Arpg.Api.Accounts;

public static class AccountEndpoints
{
    public static void MapAccounts(this IEndpointRouteBuilder routes)
    {
        routes.MapPost("/accounts", RegisterAsync).RequireRateLimiting(CredentialRateLimit.PolicyName);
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
