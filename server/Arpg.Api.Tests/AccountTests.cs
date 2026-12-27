using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Arpg.Api.Accounts;
using Microsoft.EntityFrameworkCore;
using Xunit;
using CompressedContent = ArpgBase.Accounts.CompressedContent;

namespace Arpg.Api.Tests;

public sealed class AccountTests(ApiFixture fixture) : IClassFixture<ApiFixture>
{
    private const string Password = "senha-de-teste";

    private readonly HttpClient _client = fixture.Application.CreateClient();

    [Fact]
    public async Task HealthRespondsWhenDatabaseIsUp()
    {
        var response = await _client.GetAsync("/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
    }

    [Fact]
    public async Task RegisteringOpensAUsableSession()
    {
        var name = CreateName();

        var signIn = await RegisterAsync(name);
        var account = await ReadCurrentAccountAsync(signIn.Token);

        Assert.Equal(signIn.Account, account);
        Assert.Equal(name, account!.Name);
    }

    [Fact]
    public async Task SigningInIgnoresNameCase()
    {
        var name = CreateName();
        var registered = await RegisterAsync(name);

        var response = await SendAsync("/sessions", name.ToUpperInvariant(), Password);
        var signIn = await response.Content.ReadFromJsonAsync<SignInResponse>();

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        Assert.Equal(registered.Account, signIn!.Account);
        Assert.NotEqual(registered.Token, signIn.Token);
    }

    [Fact]
    public async Task RepeatedNameIsRejectedEvenWithAnotherCase()
    {
        var name = CreateName();
        await RegisterAsync(name);

        var response = await SendAsync("/accounts", name.ToUpperInvariant(), Password);

        await AssertProblemAsync(response, HttpStatusCode.Conflict, AccountError.NameTaken);
    }

    [Fact]
    public async Task SimultaneousRegistrationsCreateOneAccount()
    {
        var name = CreateName();

        var responses = await Task.WhenAll(
            Enumerable.Range(0, 6).Select(_ => SendAsync("/accounts", name, Password)));

        Assert.Single(responses, response => response.StatusCode == HttpStatusCode.Created);
        Assert.Equal(5, responses.Count(response => response.StatusCode == HttpStatusCode.Conflict));
    }

    [Theory]
    [InlineData("ab", Password, AccountError.InvalidName)]
    [InlineData("nome com espaço", Password, AccountError.InvalidName)]
    [InlineData("nome_valido\n", Password, AccountError.InvalidName)]
    [InlineData(null, Password, AccountError.InvalidName)]
    [InlineData("nome_valido", "curta", AccountError.InvalidPassword)]
    [InlineData("nome_valido", null, AccountError.InvalidPassword)]
    public async Task InvalidCredentialsAreRejected(string? name, string? password, AccountError expectedError)
    {
        var response = await SendAsync("/accounts", name, password);

        await AssertProblemAsync(response, HttpStatusCode.BadRequest, expectedError);
    }

    [Fact]
    public async Task WrongPasswordAndUnknownAccountLookTheSame()
    {
        var name = CreateName();
        await RegisterAsync(name);

        var wrongPassword = await SendAsync("/sessions", name, "outra-senha-errada");
        var unknownAccount = await SendAsync("/sessions", CreateName(), Password);

        await AssertProblemAsync(wrongPassword, HttpStatusCode.Unauthorized, AccountError.WrongCredentials);
        await AssertProblemAsync(unknownAccount, HttpStatusCode.Unauthorized, AccountError.WrongCredentials);
    }

    [Fact]
    public async Task SigningOutRevokesTheSession()
    {
        var signIn = await RegisterAsync(CreateName());

        var signOut = await SendWithTokenAsync(HttpMethod.Delete, "/sessions/current", signIn.Token);

        Assert.Equal(HttpStatusCode.NoContent, signOut.StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, await ReadStatusAsync(signIn.Token));
    }

    [Fact]
    public async Task SigningInAgainClosesThePreviousSession()
    {
        var name = CreateName();
        var first = await RegisterAsync(name);

        var second = await (await SendAsync("/sessions", name, Password)).Content.ReadFromJsonAsync<SignInResponse>();

        Assert.Equal(HttpStatusCode.Unauthorized, await ReadStatusAsync(first.Token));
        Assert.Equal(HttpStatusCode.OK, await ReadStatusAsync(second!.Token));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("token-inventado")]
    public async Task MissingOrInventedTokenIsUnauthorized(string? token)
    {
        Assert.Equal(HttpStatusCode.Unauthorized, await ReadStatusAsync(token));
    }

    [Fact]
    public async Task ExpiredSessionIsUnauthorized()
    {
        var signIn = await RegisterAsync(CreateName());
        await fixture.QueryAsync(database => database.Sessions
            .Where(session => session.AccountId == signIn.Account.Id)
            .ExecuteUpdateAsync(session => session.SetProperty(entry => entry.ExpiresAt, DateTimeOffset.UtcNow.AddDays(-1))));

        Assert.Equal(HttpStatusCode.Unauthorized, await ReadStatusAsync(signIn.Token));
    }

    [Fact]
    public async Task DatabaseNeverKeepsPasswordOrToken()
    {
        var signIn = await RegisterAsync(CreateName());

        var account = await fixture.QueryAsync(database =>
            database.Accounts.SingleAsync(entry => entry.Id == signIn.Account.Id));
        var session = await fixture.QueryAsync(database =>
            database.Sessions.SingleAsync(entry => entry.AccountId == signIn.Account.Id));

        Assert.StartsWith("argon2id$", account.PasswordHash);
        Assert.DoesNotContain(Password, account.PasswordHash);
        Assert.Equal(32, session.TokenHash.Length);
        Assert.NotEqual(signIn.Token, System.Text.Encoding.UTF8.GetString(session.TokenHash));
    }

    [Fact]
    public async Task TooManyAttemptsAreBlocked()
    {
        var limitedClient = fixture.CreateApplication(attemptsPerMinute: 3).CreateClient();
        var credentials = new Credentials(CreateName(), Password);

        for (var attempt = 0; attempt < 3; attempt++)
        {
            var allowed = await limitedClient.PostAsJsonAsync("/sessions", credentials);
            Assert.Equal(HttpStatusCode.Unauthorized, allowed.StatusCode);
        }

        var blocked = await limitedClient.PostAsJsonAsync("/sessions", credentials);

        Assert.Equal(HttpStatusCode.TooManyRequests, blocked.StatusCode);
    }

    [Fact]
    public async Task GuessingOnePasswordDoesNotBlockTheOtherAccounts()
    {
        var limitedClient = fixture.CreateApplication(attemptsPerMinute: 1000, attemptsPerAccount: 3).CreateClient();
        var name = CreateName();
        await RegisterAsync(name);
        var otherName = CreateName();
        await RegisterAsync(otherName);
        for (var attempt = 0; attempt < 3; attempt++)
        {
            await limitedClient.PostAsJsonAsync("/sessions", new Credentials(name, "outra-senha-errada"));
        }

        var blocked = await limitedClient.PostAsJsonAsync("/sessions", new Credentials(name.ToUpperInvariant(), Password));
        var allowed = await limitedClient.PostAsJsonAsync("/sessions", new Credentials(otherName, Password));

        await AssertProblemAsync(blocked, HttpStatusCode.TooManyRequests, AccountError.TooManyAttempts);
        Assert.Equal(HttpStatusCode.OK, allowed.StatusCode);
    }

    [Fact]
    public async Task AFloodFromOneAccountIsRefusedAndTheOthersKeepPlaying()
    {
        var limitedClient = fixture.CreateApplication(attemptsPerMinute: 1000, requestsPerSecond: 1).CreateClient();
        var flooder = await RegisterAsync(CreateName());
        var player = await RegisterAsync(CreateName());

        var flood = await Task.WhenAll(
            Enumerable.Range(0, 40).Select(_ => LoadSavesAsync(limitedClient, flooder.Token)));

        Assert.Contains(HttpStatusCode.OK, flood);
        Assert.Contains(HttpStatusCode.TooManyRequests, flood);
        Assert.Equal(HttpStatusCode.OK, await LoadSavesAsync(limitedClient, player.Token));
    }

    [Fact]
    public async Task HugeCredentialsAreRefused()
    {
        var content = CompressedContent.Create(
            new Credentials(new string('a', 1_000_000), Password),
            new JsonSerializerOptions(JsonSerializerDefaults.Web),
            isCompressionAccepted: true);

        var response = await _client.PostAsync("/accounts", content);

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, response.StatusCode);
    }

    private static async Task<HttpStatusCode> LoadSavesAsync(HttpClient client, string token)
    {
        var request = new HttpRequestMessage(HttpMethod.Get, "/saves");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return (await client.SendAsync(request)).StatusCode;
    }

    private static string CreateName() => $"t_{Guid.NewGuid():N}"[..16];

    private async Task<SignInResponse> RegisterAsync(string name)
    {
        var response = await SendAsync("/accounts", name, Password);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<SignInResponse>())!;
    }

    private Task<HttpResponseMessage> SendAsync(string path, string? name, string? password)
    {
        return _client.PostAsJsonAsync(path, new Credentials(name, password));
    }

    private async Task<AccountResponse?> ReadCurrentAccountAsync(string token)
    {
        var response = await SendWithTokenAsync(HttpMethod.Get, "/accounts/me", token);
        return await response.Content.ReadFromJsonAsync<AccountResponse>();
    }

    private async Task<HttpStatusCode> ReadStatusAsync(string? token)
    {
        return (await SendWithTokenAsync(HttpMethod.Get, "/accounts/me", token)).StatusCode;
    }

    private Task<HttpResponseMessage> SendWithTokenAsync(HttpMethod method, string path, string? token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = token is null ? null : new AuthenticationHeaderValue("Bearer", token);
        return _client.SendAsync(request);
    }

    private static async Task AssertProblemAsync(
        HttpResponseMessage response, HttpStatusCode expectedStatus, AccountError expectedError)
    {
        Assert.Equal(expectedStatus, response.StatusCode);
        var problem = await response.Content.ReadFromJsonAsync<JsonElement>();
        Assert.Equal(expectedError.ToString(), problem.GetProperty("code").GetString());
    }
}
