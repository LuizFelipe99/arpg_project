using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;

namespace ArpgBase.Accounts;

public sealed class AccountApi(HttpClient client)
{
    private const string AcceptedEncodingHeader = "X-Accepted-Encoding";

    private static readonly JsonSerializerOptions SerializerOptions = new(JsonSerializerDefaults.Web);
    private static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    private static readonly TimeSpan ConnectTimeout = TimeSpan.FromSeconds(5);
    private static readonly TimeSpan ConnectionLifetime = TimeSpan.FromMinutes(10);
    private static ApiFailure Unreachable =>
        new(ApiFailureKind.Unreachable, Localize("O servidor não respondeu. Confira o endereço e se ele está ligado."));

    private volatile bool _acceptsCompression;

    public static AccountApi? Connect(string serverAddress)
    {
        var trimmedAddress = serverAddress.Trim().TrimEnd('/');
        var fullAddress = trimmedAddress.Contains("://") ? trimmedAddress : $"http://{trimmedAddress}";
        var isValid = Uri.TryCreate($"{fullAddress}/", UriKind.Absolute, out var baseAddress)
            && (baseAddress.Scheme == Uri.UriSchemeHttp || baseAddress.Scheme == Uri.UriSchemeHttps);
        return isValid ? new AccountApi(CreateClient(baseAddress!)) : null;
    }

    private static HttpClient CreateClient(Uri baseAddress)
    {
        var handler = new SocketsHttpHandler
        {
            AutomaticDecompression = DecompressionMethods.GZip,
            ConnectTimeout = ConnectTimeout,
            PooledConnectionLifetime = ConnectionLifetime
        };
        return new HttpClient(handler) { BaseAddress = baseAddress, Timeout = RequestTimeout };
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

    public Task<ApiResult<MarketPageDocument>> SearchMarketAsync(string query, CancellationToken cancellationToken = default)
    {
        return SendAsync<MarketPageDocument>(HttpMethod.Get, $"market?{query}", null, cancellationToken);
    }

    public Task<ApiResult<OwnMarketDocument>> ListOwnMarketAsync(CancellationToken cancellationToken = default)
    {
        return SendAsync<OwnMarketDocument>(HttpMethod.Get, "market/own", null, cancellationToken);
    }

    public Task<ApiResult<ChatPageDocument>> ReadChatAsync(long? afterMessageId, CancellationToken cancellationToken)
    {
        var path = afterMessageId is null ? "chat" : $"chat?after={afterMessageId}";
        return SendAsync<ChatPageDocument>(HttpMethod.Get, path, null, cancellationToken);
    }

    public Task<ApiResult<ChatMessageDocument>> SendChatAsync(ChatDraft draft)
    {
        return SendAsync<ChatMessageDocument>(HttpMethod.Post, "chat", draft);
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

    private Task<ApiResult<TContent>> SendAsync<TContent>(
        HttpMethod method, string path, object? body = null, CancellationToken cancellationToken = default)
        where TContent : class
    {
        return Task.Run(() => ExchangeAsync<TContent>(method, path, body, cancellationToken), CancellationToken.None);
    }

    private async Task<ApiResult<TContent>> ExchangeAsync<TContent>(
        HttpMethod method, string path, object? body, CancellationToken cancellationToken)
        where TContent : class
    {
        try
        {
            using var request = new HttpRequestMessage(method, path);
            request.Content = body is null
                ? null
                : CompressedContent.Create(body, SerializerOptions, _acceptsCompression);
            using var response = await client.SendAsync(request, cancellationToken);
            _acceptsCompression |= response.Headers.TryGetValues(AcceptedEncodingHeader, out var encodings)
                && encodings.Contains(CompressedContent.Encoding);
            if (!response.IsSuccessStatusCode)
            {
                return ApiResult<TContent>.Fail(await ReadFailureAsync(response));
            }

            var content = await response.Content.ReadFromJsonAsync<TContent>(SerializerOptions, cancellationToken);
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
        if (response.StatusCode == HttpStatusCode.TooManyRequests)
        {
            return new ApiFailure(
                ApiFailureKind.Unreachable,
                LocalizeMessage(problem?.Detail ?? Localizable("Muitas tentativas. Espere um minuto e tente de novo.")),
                problem?.WaitSeconds ?? 0);
        }

        if (response.StatusCode == HttpStatusCode.Unauthorized && problem?.Code is null)
        {
            return new ApiFailure(ApiFailureKind.SignedOut, Localize("Sua sessão terminou. Entre de novo."));
        }

        return new ApiFailure(
            ApiFailureKind.Rejected, LocalizeMessage(problem?.Detail ?? Localizable("O servidor recusou o pedido.")));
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

    private sealed record ApiProblem(string? Detail, string? Code, int WaitSeconds = 0);
}
