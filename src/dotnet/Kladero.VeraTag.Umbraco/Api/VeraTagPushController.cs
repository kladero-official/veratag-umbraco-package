using Kladero.VeraTag.Umbraco.Features;
using Kladero.VeraTag.Umbraco.Errors;
using Microsoft.AspNetCore.Http;
using Microsoft.Extensions.Logging;

namespace Kladero.VeraTag.Umbraco.Api;

public sealed class VeraTagPushController(PushReceiveService receiver, ILogger<VeraTagPushController> logger)
{
    public async Task ReceiveAsync(HttpContext context)
    {
        var token = context.RequestAborted;
        try
        {
            var result = await receiver.ReceiveAsync(context.Request.Headers.Authorization.ToString(), await RequestBody.ReadAsync(context.Request, token).ConfigureAwait(false), Origin(context), token).ConfigureAwait(false);
            context.Response.StatusCode = result.Status;
            if (result.Ok) await context.Response.WriteAsJsonAsync(new { ok = true, instruction = result.Instruction, @ref = result.Ref }, token).ConfigureAwait(false);
            else await context.Response.WriteAsJsonAsync(new { ok = false, instruction = result.Instruction, @ref = result.Ref, message = result.Message }, token).ConfigureAwait(false);
        }
        catch (VeraTagError error)
        {
            context.Response.StatusCode = error.HttpStatus;
            await context.Response.WriteAsJsonAsync(new { code = ApiErrorResponse.Code(error), message = error.SafeMessage, data = new { status = error.HttpStatus } }, token).ConfigureAwait(false);
        }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError("vera[tag] push failed ({Type}).", error.GetType().Name);
            context.Response.StatusCode = 500;
            await context.Response.WriteAsJsonAsync(new { code = "veratag_internal_error", message = "Push synchronization failed.", data = new { status = 500 } }, token).ConfigureAwait(false);
        }
    }
    public static string Origin(HttpContext context) => context.Request.Scheme + "://" + context.Request.Host.ToUriComponent() + context.Request.PathBase;
}
