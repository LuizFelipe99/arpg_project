using System.Text.Json.Serialization;
using Arpg.Api.Accounts;
using Arpg.Api.Chat;
using Arpg.Api.Health;
using Arpg.Api.Market;
using Arpg.Api.Passwords;
using Arpg.Api.Persistence;
using Arpg.Api.Saves;
using Arpg.Api.Security;
using Arpg.Api.Sessions;
using ArpgBase.Authority;
using ArpgBase.Core;
using ArpgBase.Inspection;
using ArpgBase.Items;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);
var connectionString = builder.Configuration.GetConnectionString("Database")
    ?? throw new InvalidOperationException("Defina ConnectionStrings__Database com o endereço do banco.");

builder.WebHost.ConfigureKestrel(ServerLimits.Apply);
builder.Services.AddDbContextPool<ArpgDatabase>(options => options.UseNpgsql(connectionString));
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<PasswordHasher>();
builder.Services.AddScoped<SessionService>();
builder.Services.AddScoped<AccountService>();
builder.Services.AddSingleton<GameCatalog>();
builder.Services.AddSingleton(SaveLimits.Load());
builder.Services.AddSingleton<SaveGate>();
builder.Services.AddSingleton<AccountAuthority>();
builder.Services.AddScoped<DatabaseItemExchange>();
builder.Services.AddSingleton<ItemSearch>();
builder.Services.AddSingleton<MarketCatalog>();
builder.Services.AddScoped<DatabaseMarketBoard>();
builder.Services.AddScoped<MarketService>();
builder.Services.AddSingleton<ChatHub>();
builder.Services.AddScoped<ChatItemFinder>();
builder.Services.AddSingleton<DropHerald>();
builder.Services.AddScoped<SaveService>();
builder.Services.AddProblemDetails();
builder.Services.ConfigureHttpJsonOptions(options =>
    options.SerializerOptions.Converters.Add(new JsonStringEnumConverter()));
builder.Services.AddTransferCompression();
builder.Services.AddRequestRateLimit(builder.Configuration);
builder.Services.AddSingleton<SignInThrottle>();
builder.Services
    .AddAuthentication(SessionAuthenticationHandler.SchemeName)
    .AddScheme<SessionAuthenticationOptions, SessionAuthenticationHandler>(SessionAuthenticationHandler.SchemeName, null);
builder.Services.AddAuthorization();

var application = builder.Build();
application.UseExceptionHandler();
application.UseStatusCodePages();
application.UseTransferCompression();
application.UseAuthentication();
application.UseAuthorization();
application.UseRateLimiter();
application.MapHealth();
application.MapAccounts();
application.MapSessions();
application.MapSaves();
application.MapMarket();
application.MapChat();

await using (var scope = application.Services.CreateAsyncScope())
{
    await scope.ServiceProvider.GetRequiredService<ArpgDatabase>().Database.MigrateAsync();
}

await application.RunAsync();

public partial class Program;
