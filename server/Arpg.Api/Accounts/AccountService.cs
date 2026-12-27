using Arpg.Api.Passwords;
using Arpg.Api.Persistence;
using Arpg.Api.Security;
using Arpg.Api.Sessions;
using Microsoft.EntityFrameworkCore;
using Npgsql;

namespace Arpg.Api.Accounts;

public sealed class AccountService(
    ArpgDatabase database,
    PasswordHasher passwordHasher,
    SessionService sessions,
    SignInThrottle throttle,
    TimeProvider clock)
{
    public async Task<SignInResult> RegisterAsync(Credentials credentials, CancellationToken cancellationToken)
    {
        if (CredentialRules.FindProblem(credentials) is { } problem)
        {
            return SignInResult.Fail(problem);
        }

        var normalizedName = CredentialRules.Normalize(credentials.Name!);
        if (await database.Accounts.AnyAsync(account => account.NormalizedName == normalizedName, cancellationToken))
        {
            return SignInResult.Fail(AccountError.NameTaken);
        }

        var account = new Account
        {
            Id = Guid.CreateVersion7(),
            Name = credentials.Name!,
            NormalizedName = normalizedName,
            PasswordHash = await passwordHasher.HashAsync(credentials.Password!),
            CreatedAt = clock.GetUtcNow()
        };
        database.Accounts.Add(account);
        var session = sessions.Open(account);
        if (!await TrySaveNewAccountAsync(cancellationToken))
        {
            return SignInResult.Fail(AccountError.NameTaken);
        }

        return SignInResult.Succeed(account, session);
    }

    public async Task<SignInResult> SignInAsync(Credentials credentials, CancellationToken cancellationToken)
    {
        if (CredentialRules.FindProblem(credentials) is not null)
        {
            return SignInResult.Fail(AccountError.WrongCredentials);
        }

        var normalizedName = CredentialRules.Normalize(credentials.Name!);
        if (!throttle.TryAttempt(normalizedName))
        {
            return SignInResult.Fail(AccountError.TooManyAttempts);
        }

        var account = await database.Accounts
            .SingleOrDefaultAsync(candidate => candidate.NormalizedName == normalizedName, cancellationToken);
        if (!await passwordHasher.VerifyAsync(credentials.Password!, account?.PasswordHash) || account is null)
        {
            return SignInResult.Fail(AccountError.WrongCredentials);
        }

        await sessions.CloseAllAsync(account.Id, cancellationToken);
        var session = sessions.Open(account);
        await database.SaveChangesAsync(cancellationToken);
        return SignInResult.Succeed(account, session);
    }

    private async Task<bool> TrySaveNewAccountAsync(CancellationToken cancellationToken)
    {
        try
        {
            await database.SaveChangesAsync(cancellationToken);
            return true;
        }
        catch (DbUpdateException exception)
            when (exception.InnerException is PostgresException { SqlState: PostgresErrorCodes.UniqueViolation })
        {
            return false;
        }
    }
}
