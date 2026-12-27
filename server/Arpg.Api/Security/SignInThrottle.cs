using System.Threading.RateLimiting;

namespace Arpg.Api.Security;

public sealed class SignInThrottle(IConfiguration configuration) : IDisposable
{
    private const int DefaultAttemptsPerAccount = 10;

    private readonly PartitionedRateLimiter<string> _limiter = PartitionedRateLimiter.Create<string, string>(
        normalizedName => RateLimitPartition.GetFixedWindowLimiter(
            normalizedName,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = configuration.GetValue("Credentials:AttemptsPerAccount", DefaultAttemptsPerAccount),
                Window = TimeSpan.FromMinutes(1)
            }));

    public bool TryAttempt(string normalizedName)
    {
        using var lease = _limiter.AttemptAcquire(normalizedName);
        return lease.IsAcquired;
    }

    public void Dispose() => _limiter.Dispose();
}
