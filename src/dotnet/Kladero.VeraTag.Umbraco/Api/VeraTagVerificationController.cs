using Kladero.VeraTag.Umbraco.Features;
using Microsoft.AspNetCore.Http;
namespace Kladero.VeraTag.Umbraco.Api;

public sealed class VeraTagVerificationController(VerificationFileService verification)
{
    public async Task ServeAsync(HttpContext context, string token)
    {
        if (verification.ReadPublic(token) is not { } value) { context.Response.StatusCode = 404; return; }
        context.Response.ContentType = "text/plain; charset=utf-8";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers.CacheControl = "no-store";
        if (!HttpMethods.IsHead(context.Request.Method)) await context.Response.WriteAsync(value, context.RequestAborted).ConfigureAwait(false);
    }
}
