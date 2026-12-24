using System.Security.Claims;

namespace Arpg.Api.Security;

public static class ClaimsPrincipalExtensions
{
    public static Guid GetAccountId(this ClaimsPrincipal user) => Guid.Parse(Read(user, ClaimTypes.NameIdentifier));

    public static string GetAccountName(this ClaimsPrincipal user) => Read(user, ClaimTypes.Name);

    public static Guid GetSessionId(this ClaimsPrincipal user) => Guid.Parse(Read(user, ClaimTypes.Sid));

    private static string Read(ClaimsPrincipal user, string claimType)
    {
        return user.FindFirstValue(claimType)
            ?? throw new InvalidOperationException($"A sessão não tem o dado {claimType}.");
    }
}
