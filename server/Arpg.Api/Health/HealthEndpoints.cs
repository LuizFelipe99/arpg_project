using Arpg.Api.Persistence;

namespace Arpg.Api.Health;

public static class HealthEndpoints
{
    public static void MapHealth(this IEndpointRouteBuilder routes)
    {
        routes.MapGet("/health", CheckAsync);
    }

    private static async Task<IResult> CheckAsync(ArpgDatabase database, CancellationToken cancellationToken)
    {
        return await database.Database.CanConnectAsync(cancellationToken)
            ? Results.Ok(new { status = "ok" })
            : Results.Problem("O banco de dados não respondeu.", statusCode: StatusCodes.Status503ServiceUnavailable);
    }
}
