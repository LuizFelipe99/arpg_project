using Arpg.Api.Accounts;
using Arpg.Api.Persistence;
using Microsoft.EntityFrameworkCore;

namespace Arpg.Api.Sessions;

public sealed class SessionService(ArpgDatabase database, TimeProvider clock)
{
    private static readonly TimeSpan Lifetime = TimeSpan.FromDays(30);

    public OpenedSession Open(Account account)
    {
        var token = SessionToken.Create();
        var createdAt = clock.GetUtcNow();
        var expiresAt = createdAt + Lifetime;
        database.Sessions.Add(new AccountSession
        {
            Id = Guid.CreateVersion7(),
            AccountId = account.Id,
            TokenHash = SessionToken.Hash(token),
            CreatedAt = createdAt,
            ExpiresAt = expiresAt
        });
        return new OpenedSession(token, expiresAt);
    }

    public Task<AccountSession?> FindAsync(string token, CancellationToken cancellationToken)
    {
        var tokenHash = SessionToken.Hash(token);
        var now = clock.GetUtcNow();
        return database.Sessions
            .AsNoTracking()
            .Include(session => session.Account)
            .SingleOrDefaultAsync(
                session => session.TokenHash == tokenHash && session.ExpiresAt > now, cancellationToken);
    }

    public Task CloseAsync(Guid sessionId, CancellationToken cancellationToken)
    {
        return database.Sessions.Where(session => session.Id == sessionId).ExecuteDeleteAsync(cancellationToken);
    }

    public Task RemoveExpiredAsync(Guid accountId, CancellationToken cancellationToken)
    {
        var now = clock.GetUtcNow();
        return database.Sessions
            .Where(session => session.AccountId == accountId && session.ExpiresAt <= now)
            .ExecuteDeleteAsync(cancellationToken);
    }
}
