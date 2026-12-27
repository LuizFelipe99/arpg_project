using System.IO.Compression;
using Microsoft.AspNetCore.ResponseCompression;

namespace Arpg.Api.Security;

public static class TransferCompression
{
    public const string AcceptedEncodingHeader = "X-Accepted-Encoding";
    public const string AcceptedEncoding = "gzip";

    public static void AddTransferCompression(this IServiceCollection services)
    {
        services.AddRequestDecompression();
        services.AddResponseCompression(options => options.Providers.Add<GzipCompressionProvider>());
        services.Configure<GzipCompressionProviderOptions>(options => options.Level = CompressionLevel.Fastest);
    }

    public static void UseTransferCompression(this IApplicationBuilder application)
    {
        application.Use((context, next) =>
        {
            context.Response.Headers[AcceptedEncodingHeader] = AcceptedEncoding;
            return next(context);
        });
        application.UseResponseCompression();
        application.UseRequestDecompression();
    }
}
