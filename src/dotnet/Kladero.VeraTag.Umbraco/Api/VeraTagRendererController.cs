using Kladero.VeraTag.Umbraco.Features;
using Microsoft.AspNetCore.Http;
namespace Kladero.VeraTag.Umbraco.Api;

public sealed class VeraTagRendererController(RenderScriptCache cache)
{
    public async Task ServeAsync(HttpContext context, string file)
    {
        if (!context.Request.Query.TryGetValue("v", out var versions) || versions.Count != 1 || versions[0] is not { } version || await cache.OpenCurrentAsync(file, version, context.RequestAborted).ConfigureAwait(false) is not { } bytes) { context.Response.StatusCode = 404; return; }
        context.Response.ContentType = "text/javascript; charset=utf-8";
        context.Response.Headers["X-Content-Type-Options"] = "nosniff";
        context.Response.Headers.CacheControl = "public, max-age=300";
        context.Response.ContentLength = bytes.Length;
        if (!HttpMethods.IsHead(context.Request.Method)) await context.Response.Body.WriteAsync(bytes, context.RequestAborted).ConfigureAwait(false);
    }
}
