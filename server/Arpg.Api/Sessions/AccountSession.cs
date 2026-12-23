using Arpg.Api.Accounts;

namespace Arpg.Api.Sessions;

public sealed class AccountSession
{
    public required Guid Id { get; init; }
    public required Guid AccountId { get; init; }
    public required byte[] TokenHash { get; init; }
    public required DateTimeOffset CreatedAt { get; init; }
    public required DateTimeOffset ExpiresAt { get; init; }
    public Account Account { get; init; } = null!;
}

public sealed record OpenedSession(string Token, DateTimeOffset ExpiresAt);
