using System.Threading.RateLimiting;

namespace Arpg.Api.Security;

public static class RequestRateLimit
{
    public const string CredentialPolicy = "credentials";
    public const string AccountPolicy = "account";

    private const int DefaultAttemptsPerMinute = 30;
    private const int DefaultRequestsPerSecond = 30;
    private const int BurstSeconds = 4;
    private const int WaitingRequestsPerAccount = 20;

    public static void AddRequestRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        var attemptsPerMinute = configuration.GetValue("Credentials:AttemptsPerMinute", DefaultAttemptsPerMinute);
        var requestsPerSecond = configuration.GetValue("Requests:PerSecond", DefaultRequestsPerSecond);
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) => await DescribeRejection().ExecuteAsync(context.HttpContext);
            options.AddPolicy(CredentialPolicy, context => LimitAddress(context, attemptsPerMinute));
            options.AddPolicy(AccountPolicy, context => LimitAccount(context, requestsPerSecond));
        });
    }

    private static RateLimitPartition<string> LimitAddress(HttpContext context, int attemptsPerMinute)
    {
        return RateLimitPartition.GetFixedWindowLimiter(
            context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
            _ => new FixedWindowRateLimiterOptions
            {
                PermitLimit = attemptsPerMinute,
                Window = TimeSpan.FromMinutes(1)
            });
    }

    private static RateLimitPartition<Guid> LimitAccount(HttpContext context, int requestsPerSecond)
    {
        return RateLimitPartition.GetTokenBucketLimiter(
            context.User.GetAccountId(),
            _ => new TokenBucketRateLimiterOptions
            {
                TokenLimit = requestsPerSecond * BurstSeconds,
                TokensPerPeriod = requestsPerSecond,
                ReplenishmentPeriod = TimeSpan.FromSeconds(1),
                QueueLimit = WaitingRequestsPerAccount,
                QueueProcessingOrder = QueueProcessingOrder.OldestFirst
            });
    }

    private static IResult DescribeRejection()
    {
        return Results.Problem(
            "Muitas tentativas. Espere um minuto e tente de novo.",
            statusCode: StatusCodes.Status429TooManyRequests,
            extensions: new Dictionary<string, object?> { ["code"] = "TooManyAttempts" });
    }
}
