using System.Text;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Storage;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;
using Microsoft.AspNetCore.Http.Extensions;
using System.Globalization;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class FrontendHtmlInjector(VeraTagRepositories snapshots, DisclosurePayloadResolver resolver, RenderScriptCache renderers, ILogger<FrontendHtmlInjector> logger)
{
    // Any public HTML page can carry disclosures, whether Umbraco's content routing or the site's own code renders it;
    // only addresses with stored disclosures are changed.
    public async Task WriteIfEligibleAsync(HttpContext context, Func<Task> next)
    {
        var request = context.Request;
        if (!HttpMethods.IsGet(request.Method) || request.Path.StartsWithSegments("/umbraco", StringComparison.OrdinalIgnoreCase) || request.Path.StartsWithSegments("/App_Plugins", StringComparison.OrdinalIgnoreCase) || request.Path.StartsWithSegments("/veratag", StringComparison.OrdinalIgnoreCase) || request.Path.StartsWithSegments("/.well-known", StringComparison.OrdinalIgnoreCase) || request.Headers.ContainsKey("Range") || request.Headers.XRequestedWith == "XMLHttpRequest") { await next().ConfigureAwait(false); return; }
        var response = context.Response;
        var original = response.Body;
        using var buffer = new MemoryStream();
        response.Body = buffer;
        try
        {
            await next().ConfigureAwait(false);
            if (response.StatusCode != 200 || response.HasStarted || response.ContentType is null || !response.ContentType.StartsWith("text/html", StringComparison.OrdinalIgnoreCase) || response.Headers.ContainsKey("Content-Encoding") || buffer.Length > 10_000_000 || snapshots.Read() is not { } snapshot)
            { buffer.Position = 0; await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false); return; }
            var uri = new Uri(request.GetEncodedUrl());
            var origin = new Uri(uri.GetLeftPart(UriPartial.Authority));
            var result = resolver.Resolve(snapshot, origin, uri, request.Headers.AcceptLanguage.ToString(), CultureInfo.CurrentUICulture.Name);
            if (result.Payload is null) { buffer.Position = 0; await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false); return; }
            var html = Encoding.UTF8.GetString(buffer.ToArray());
            var head = html.IndexOf("</head>", StringComparison.OrdinalIgnoreCase);
            var body = html.IndexOf("</body>", StringComparison.OrdinalIgnoreCase);
            if (head < 0 || body <= head || html.LastIndexOf("</head>", StringComparison.OrdinalIgnoreCase) != head || html.LastIndexOf("</body>", StringComparison.OrdinalIgnoreCase) != body || html.Contains("id=\"disclosure-data\"", StringComparison.OrdinalIgnoreCase))
            { logger.LogWarning("vera[tag] skipped HTML injection because closing markers were absent, duplicated or already processed."); buffer.Position = 0; await buffer.CopyToAsync(original, context.RequestAborted).ConfigureAwait(false); return; }
            var scripts = new StringBuilder();
            foreach (var renderer in result.RequiredRenderers)
                if (await renderers.OpenCurrentAsync(renderer.FileName, renderer.RequiredVersion, context.RequestAborted).ConfigureAwait(false) is not null)
                    scripts.Append("<script src=\"/veratag/render-scripts/").Append(Uri.EscapeDataString(renderer.FileName)).Append("?v=").Append(Uri.EscapeDataString(renderer.RequiredVersion)).Append("\"></script>");
            html = html.Insert(body, scripts.ToString()).Insert(head, "<script type=\"application/json\" id=\"disclosure-data\">" + Encoding.UTF8.GetString(VeraTagJsonCodec.Encode(result.Payload)) + "</script>");
            var bytes = Encoding.UTF8.GetBytes(html);
            response.Headers.Remove("ETag");
            response.Headers.Remove("Last-Modified");
            response.Headers.CacheControl = "private, no-store";
            response.Headers.Append("Vary", "Accept-Language");
            response.ContentLength = bytes.Length;
            await original.WriteAsync(bytes, context.RequestAborted).ConfigureAwait(false);
        }
        finally { response.Body = original; }
    }
}
