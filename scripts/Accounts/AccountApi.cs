using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ArpgBase.Accounts;

public sealed class AccountApi(HttpClient client)
{
    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly ApiFailure Unreachable =
        new(ApiFailureKind.Unreachable, "O servidor não respondeu. Confira o endereço e se ele está ligado.");

    public static AccountApi? Connect(string serverAddress)
    {
        var trimmedAddress = serverAddress.Trim().TrimEnd('/');
        var fullAddress = trimmedAddress.Contains("://") ? trimmedAddress : $"http://{trimmedAddress}";
        var isValid = Uri.TryCreate($"{fullAddress}/", UriKind.Absolute, out var baseAddress)
            && (baseAddress.Scheme == Uri.UriSchemeHttp || baseAddress.Scheme == Uri.UriSchemeHttps);
        return isValid ? new AccountApi(new HttpClient { BaseAddress = baseAddress, Timeout = RequestTimeout }) : null;
    }

    public Task<ApiResult<SignedInAccount>> RegisterAsync(Credentials credentials)
    {
        return SendAsync<SignedInAccount>(HttpMethod.Post, "accounts", credentials);
    }

    public Task<ApiResult<SignedInAccount>> SignInAsync(Credentials credentials)
    {
        return SendAsync<SignedInAccount>(HttpMethod.Post, "sessions", credentials);
    }

    public Task<ApiResult<AccountProfile>> FindAccountAsync() => SendAsync<AccountProfile>(HttpMethod.Get, "accounts/me");

    public Task<ApiResult<AccountSnapshot>> LoadSavesAsync() => SendAsync<AccountSnapshot>(HttpMethod.Get, "saves");

    public Task<ApiResult<ActionReply>> RunAsync(ActionRequest request)
    {
        return SendAsync<ActionReply>(HttpMethod.Post, "actions", request);
    }

    public Task<ApiResult<MarketPageDocument>> SearchMarketAsync(string query)
    {
        return SendAsync<MarketPageDocument>(HttpMethod.Get, $"market?{query}");
    }

    public Task<ApiResult<OwnMarketDocument>> ListOwnMarketAsync()
    {
        return SendAsync<OwnMarketDocument>(HttpMethod.Get, "market/own");
    }

    public async Task SignOutAsync()
    {
        try
        {
            using var response = await client.DeleteAsync("sessions/current");
        }
        catch (Exception exception) when (IsConnectionProblem(exception))
        {
        }
    }

    public void UseToken(string token)
    {
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
    }

    private async Task<ApiResult<TContent>> SendAsync<TContent>(HttpMethod method, string path, object? body = null)
        where TContent : class
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Content = body is null ? null : JsonContent.Create(body, body.GetType(), options: SerializerOptions);
            using var response = await client.SendAsync(request);
            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<TContent>.Fail(await ReadFailureAsync(response));
            }

            var content = await response.Content.ReadFromJsonAsync<TContent>(SerializerOptions);
            return content is null ? ApiResult<TContent>.Fail(Unreachable) : ApiResult<TContent>.Succeed(content);
        }
        catch (Exception exception) when (IsConnectionProblem(exception))
        {
            return ApiResult<TContent>.Fail(Unreachable);
        }
    }

    private static bool IsConnectionProblem(Exception exception)
    {
        return exception is HttpRequestException or TaskCanceledException or IOException or JsonException;
    }

    private static async Task<ApiFailure> ReadFailureAsync(HttpResponseMessage response)
    {
        if (response.StatusCode >= HttpStatusCode.InternalServerError)
        {
            return Unreachable;
        }

        var problem = await ReadProblemAsync(response);
        if (response.StatusCode == HttpStatusCode.Unauthorized && problem?.Code is null)
        {
            return new ApiFailure(ApiFailureKind.SignedOut, "Sua sessão terminou. Entre de novo.");
        }

        return new ApiFailure(ApiFailureKind.Rejected, problem?.Detail ?? "O servidor recusou o pedido.");
    }

    private static async Task<ApiProblem?> ReadProblemAsync(HttpResponseMessage response)
    {
        try
        {
            return await response.Content.ReadFromJsonAsync<ApiProblem>(SerializerOptions);
        }
        catch (JsonException)
        {
            return null;
        }
    }

    private sealed record ApiProblem(string? Detail, string? Code);
}
