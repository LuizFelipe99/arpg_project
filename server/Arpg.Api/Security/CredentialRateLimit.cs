using System.Threading.RateLimiting;

namespace Arpg.Api.Security;

public static class CredentialRateLimit
{
    public const string PolicyName = "credentials";

    private const int DefaultAttemptsPerMinute = 10;

    public static void AddCredentialRateLimit(this IServiceCollection services, IConfiguration configuration)
    {
        services.AddRateLimiter(options =>
        {
            options.RejectionStatusCode = StatusCodes.Status429TooManyRequests;
            options.OnRejected = async (context, _) => await DescribeRejection().ExecuteAsync(context.HttpContext);
            options.AddPolicy(PolicyName, context => RateLimitPartition.GetFixedWindowLimiter(
                context.Connection.RemoteIpAddress?.ToString() ?? string.Empty,
                _ => new FixedWindowRateLimiterOptions
                {
                    PermitLimit = configuration.GetValue("Credentials:AttemptsPerMinute", DefaultAttemptsPerMinute),
                    Window = TimeSpan.FromMinutes(1)
                }));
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
