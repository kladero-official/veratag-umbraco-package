using Kladero.VeraTag.Umbraco.Api;
using Kladero.VeraTag.Umbraco.Features;
using Microsoft.AspNetCore.Http;
namespace Kladero.VeraTag.Umbraco.Bootstrap;

public sealed class VeraTagPublicMiddleware(RequestDelegate next)
{
    public async Task InvokeAsync(HttpContext context, VeraTagPushController push, VeraTagVerificationController verification, VeraTagRendererController renderer)
    {
        var path = context.Request.Path.Value ?? string.Empty;
        if (path == "/veratag/v1/push-api/receive")
        {
            if (!HttpMethods.IsPost(context.Request.Method)) { context.Response.StatusCode = 405; return; }
            await push.ReceiveAsync(context).ConfigureAwait(false); return;
        }
        const string verifyPrefix = "/.well-known/veratag-verify-";
        const string renderPrefix = "/veratag/render-scripts/";
        if (path.StartsWith(verifyPrefix, StringComparison.Ordinal) || path.StartsWith(renderPrefix, StringComparison.Ordinal))
        {
            if (!HttpMethods.IsGet(context.Request.Method) && !HttpMethods.IsHead(context.Request.Method)) { context.Response.StatusCode = 405; return; }
            if (path.StartsWith(verifyPrefix, StringComparison.Ordinal) && path.EndsWith(".txt", StringComparison.Ordinal)) await verification.ServeAsync(context, path[verifyPrefix.Length..^4]).ConfigureAwait(false);
            else if (path.StartsWith(renderPrefix, StringComparison.Ordinal)) await renderer.ServeAsync(context, path[renderPrefix.Length..]).ConfigureAwait(false);
            else context.Response.StatusCode = 404;
            return;
        }
        await next(context).ConfigureAwait(false);
    }
}
