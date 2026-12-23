namespace Arpg.Api.Accounts;

public sealed record Credentials(string? Name, string? Password);

public sealed record AccountResponse(Guid Id, string Name);

public sealed record SignInResponse(AccountResponse Account, string Token, DateTimeOffset ExpiresAt);
