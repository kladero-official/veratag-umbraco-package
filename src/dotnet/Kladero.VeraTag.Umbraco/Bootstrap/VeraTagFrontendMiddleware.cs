using Kladero.VeraTag.Umbraco.Features;
using Microsoft.AspNetCore.Http;

namespace Kladero.VeraTag.Umbraco.Bootstrap;

public sealed class VeraTagFrontendMiddleware(RequestDelegate next)
{
    public Task InvokeAsync(HttpContext context, FrontendHtmlInjector injector) => injector.WriteIfEligibleAsync(context, () => next(context));
}
