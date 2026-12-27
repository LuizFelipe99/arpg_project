using Arpg.Api.Persistence;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace Arpg.Api.Tests;

public sealed class ApiFixture : IAsyncLifetime
{
    private const int UnlimitedAttempts = 10000;
    private const int UnlimitedRequests = 10000;

    private readonly PostgreSqlContainer _database = new PostgreSqlBuilder("postgres:17-alpine").Build();
    private readonly List<WebApplicationFactory<Program>> _applications = [];

    public WebApplicationFactory<Program> Application { get; private set; } = null!;

    public async Task InitializeAsync()
    {
        await _database.StartAsync();
        Application = CreateApplication(UnlimitedAttempts);
    }

    public async Task DisposeAsync()
    {
        foreach (var application in _applications)
        {
            await application.DisposeAsync();
        }

        await _database.DisposeAsync();
    }

    public WebApplicationFactory<Program> CreateApplication(
        int attemptsPerMinute, int attemptsPerAccount = UnlimitedAttempts, int requestsPerSecond = UnlimitedRequests)
    {
        var application = new WebApplicationFactory<Program>().WithWebHostBuilder(host =>
        {
            host.UseSetting("ConnectionStrings:Database", _database.GetConnectionString());
            host.UseSetting("Credentials:AttemptsPerMinute", attemptsPerMinute.ToString());
            host.UseSetting("Credentials:AttemptsPerAccount", attemptsPerAccount.ToString());
            host.UseSetting("Requests:PerSecond", requestsPerSecond.ToString());
        });
        _applications.Add(application);
        return application;
    }

    public async Task<TResult> QueryAsync<TResult>(Func<ArpgDatabase, Task<TResult>> query)
    {
        await using var scope = Application.Services.CreateAsyncScope();
        return await query(scope.ServiceProvider.GetRequiredService<ArpgDatabase>());
    }
}
