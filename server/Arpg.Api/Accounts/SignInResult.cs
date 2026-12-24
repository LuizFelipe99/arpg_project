using Arpg.Api.Sessions;

namespace Arpg.Api.Accounts;

public sealed record SignInResult(SignInResponse? Response, AccountError? Error)
{
    public static SignInResult Succeed(Account account, OpenedSession session)
    {
        return new SignInResult(
            new SignInResponse(new AccountResponse(account.Id, account.Name), session.Token, session.ExpiresAt), null);
    }

    public static SignInResult Fail(AccountError error) => new(null, error);
}
