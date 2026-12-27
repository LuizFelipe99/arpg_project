using Microsoft.AspNetCore.Server.Kestrel.Core;

namespace Arpg.Api.Security;

public static class ServerLimits
{
    public const long CredentialRequestBytes = 8 * 1024;

    private const long DefaultRequestBytes = 64 * 1024;
    private const long MaximumConnections = 500;

    private static readonly TimeSpan HeadersTimeout = TimeSpan.FromSeconds(10);

    public static void Apply(KestrelServerOptions options)
    {
        options.AddServerHeader = false;
        options.Limits.MaxRequestBodySize = DefaultRequestBytes;
        options.Limits.MaxConcurrentConnections = MaximumConnections;
        options.Limits.RequestHeadersTimeout = HeadersTimeout;
    }
}
