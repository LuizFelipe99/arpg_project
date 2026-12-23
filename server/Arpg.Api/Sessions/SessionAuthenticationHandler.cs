using System.Net.Http.Headers;
using System.Security.Claims;
using System.Text.Encodings.Web;
using Microsoft.AspNetCore.Authentication;
using Microsoft.Extensions.Options;

namespace Arpg.Api.Sessions;

public sealed class SessionAuthenticationOptions : AuthenticationSchemeOptions;

public sealed class SessionAuthenticationHandler(
    IOptionsMonitor<SessionAuthenticationOptions> options,
    ILoggerFactory loggerFactory,
    UrlEncoder encoder,
    SessionService sessions) : AuthenticationHandler<SessionAuthenticationOptions>(options, loggerFactory, encoder)
{
    public const string SchemeName = "Bearer";

    protected override async Task<AuthenticateResult> HandleAuthenticateAsync()
    {
        if (ReadToken() is not { } token)
        {
            return AuthenticateResult.NoResult();
        }

        if (await sessions.FindAsync(token, Context.RequestAborted) is not { } session)
        {
            return AuthenticateResult.Fail("Sessão inválida ou expirada.");
        }

        return AuthenticateResult.Success(new AuthenticationTicket(CreateUser(session), SchemeName));
    }

    private string? ReadToken()
    {
        var isValid = AuthenticationHeaderValue.TryParse(Request.Headers.Authorization, out var header)
            && string.Equals(header.Scheme, SchemeName, StringComparison.OrdinalIgnoreCase)
            && !string.IsNullOrWhiteSpace(header.Parameter);
        return isValid ? header!.Parameter : null;
    }

    private static ClaimsPrincipal CreateUser(AccountSession session)
    {
        var claims = new[]
        {
            new Claim(ClaimTypes.NameIdentifier, session.AccountId.ToString()),
            new Claim(ClaimTypes.Name, session.Account.Name),
            new Claim(ClaimTypes.Sid, session.Id.ToString())
        };
        return new ClaimsPrincipal(new ClaimsIdentity(claims, SchemeName));
    }
}
