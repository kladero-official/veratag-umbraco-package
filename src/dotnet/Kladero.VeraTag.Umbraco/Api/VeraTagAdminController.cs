using System.Text.Json;
using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Bootstrap;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Features;
using Kladero.VeraTag.Umbraco.Settings;
using Kladero.VeraTag.Umbraco.Storage;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Extensions.Logging;
using Umbraco.Cms.Api.Management.Controllers;
using Umbraco.Cms.Api.Management.Routing;
using Asp.Versioning;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Api;

[ApiVersion("1.0")]
[VersionedApiBackOfficeRoute("veratag")]
[Authorize(Policy = "BackOfficeAccess")]
public sealed class VeraTagAdminController(AdminAuthorization authorization, ConnectionState state, VeraTagRepositories snapshots, PullSynchronizationService pulls, ContentOverviewService content, RenderScriptCache renderers, PushApiConfigurationService push, VerificationFileService verification, ConnectionResetService reset, HostSetupService hostSetup, BackofficeBootstrapService bootstrap, BackendGateway backend, VeraTagEndpoints endpoints, MutationGate gate, ILogger<VeraTagAdminController> logger) : ManagementApiControllerBase
{
    private CancellationToken Token => HttpContext.RequestAborted;
    private string Origin => VeraTagPushController.Origin(HttpContext);
    private string ReceivingUrl => Origin + "/veratag/v1/push-api/receive";
    private async Task<IActionResult> ExecuteAsync<T>(Func<Task<T>> work)
    {
        Response.Headers.CacheControl = "no-store";
        try { authorization.Require(HttpContext); return new JsonResult(await work().ConfigureAwait(false), WireValues.Options); }
        catch (VeraTagError error) { return StatusCode(error.HttpStatus, new { code = ApiErrorResponse.Code(error), message = error.SafeMessage, data = new { status = error.HttpStatus } }); }
        catch (Exception error) when (error is not OperationCanceledException)
        {
            logger.LogError("vera[tag] administration request failed ({Type}).", error.GetType().Name);
            return StatusCode(500, new { code = "veratag_internal_error", message = "The vera[tag] request could not be completed.", data = new { status = 500 } });
        }
    }
    private Task<IActionResult> Read<T>(Func<T> work) => ExecuteAsync(() => Task.FromResult(work()));
    private Task<IActionResult> Mutate<T>(Func<Task<T>> work) => ExecuteAsync(() => gate.RunAsync(work, Token));
    private Task<byte[]> Body() => RequestBody.ReadAsync(Request, Token);
    private async Task EmptyBody() => VeraTagJsonDecoders.DecodeHostSetupRequest(await Body().ConfigureAwait(false));
    private async Task<IReadOnlyDictionary<string, J>> BodyFields(params string[] names)
    {
        var fields = WireValues.Object(VeraTagJsonDecoders.DecodeDocument(await Body().ConfigureAwait(false), VeraTagErrorCode.InvalidAdminRequestError)).Properties;
        if (fields.Count != names.Length || names.Any(name => !fields.ContainsKey(name))) throw WireValues.Invalid("Unexpected or missing request fields.");
        return fields;
    }
    private async Task<JsonElement> SettingsAsync()
    {
        var channel = snapshots.Read()?.Channel;
        var language = channel?.LanguageSettings;
        var status = pulls.ReadStatus();
        var compatibility = await backend.CompatibilityAsync(endpoints.GetPushConfigurationUri(), Token).ConfigureAwait(false);
        var data = new Dictionary<string, J>(StringComparer.Ordinal)
        {
            ["apiKey"] = new J.StringValue(state.ApiKey),
            ["channelDashboardUrl"] = new J.StringValue(channel is null ? "" : bootstrap.DashboardUrl()),
            ["channelDisplayName"] = new J.StringValue(channel?.DisplayName ?? ""),
            ["channelVisitorDisclosureLanguageSettings"] = WireValues.Encode(new { preferredMode = language is null ? "" : language.PreferredMode == VisitorMode.VisitorPreferred ? "visitor_preferred" : "server_preferred", fallbackLanguageBcp47 = language?.FallbackLanguageBcp47 ?? "", hasBeenSynced = language?.HasBeenSynced == true }),
            ["compatibility"] = WireValues.Encode(new { status = compatibility.Status, message = compatibility.Message }),
            ["hasConnectedSuccessfullyAtLeastOnce"] = new J.BooleanValue(state.ReadFlag("connected")),
            ["hostSetup"] = WireValues.Encode(hostSetup.Read()),
            ["lastPullSynchronizationStatus"] = VeraTagJsonDecoders.DecodeJsonValue(status.LastPullSynchronizationStatus),
            ["veratagDashboardBaseUrl"] = new J.StringValue(GeneratedBuildConfig.DashboardBaseUrl)
        };
        return WireValues.Json(new J.ObjectValue(data));
    }
    [HttpGet("bootstrap")]
    public Task<IActionResult> GetBootstrap([FromQuery] string page) => Read(() =>
    {
        var user = authorization.Require(HttpContext);
        return bootstrap.Create(HttpContext, page, user.Name ?? throw WireValues.Invalid("Backoffice user name unavailable."), user.Language ?? throw WireValues.Invalid("Backoffice user language unavailable."));
    });
    [HttpGet("settings")]
    public Task<IActionResult> GetSettings() => ExecuteAsync(SettingsAsync);
    [HttpPost("settings")]
    public Task<IActionResult> UpdateSettings() => ExecuteAsync(async () =>
    {
        var body = VeraTagJsonDecoders.DecodeSettingsUpdate(await Body().ConfigureAwait(false)
        );
        await pulls.SaveKeyAndPullAsync(body.ApiKey,
            Token).ConfigureAwait(false);
        return await SettingsAsync().ConfigureAwait(false);
    });
    [HttpPut("visitor-disclosure-language-settings")]
    public Task<IActionResult> UpdateLanguage() => Mutate(async () =>
    {
        var raw = await Body().ConfigureAwait(false);
        var fields = WireValues.Object(VeraTagJsonDecoders.DecodeDocument(raw, VeraTagErrorCode.InvalidAdminRequestError));
        if (fields.Properties.Count != 2) throw WireValues.Invalid("Expected language mode and fallback language.");
        VeraTagJsonDecoders.DecodeLanguageSettings(raw);
        var response = await backend.SendAsync(HttpMethod.Put, endpoints.GetLanguageSettingsUri(), Token, raw).ConfigureAwait(false);
        var accepted = VeraTagJsonDecoders.DecodeLanguageSettings(response.Bytes.Span);
        if (snapshots.ReadRaw() is not { } snapshot) throw WireValues.Invalid("Complete an initial pull first.");
        var mode = accepted.PreferredMode == VisitorMode.VisitorPreferred ? "visitor_preferred" : "server_preferred";
        var channel = WireValues.Replace(snapshot.Properties["channelDetails"], "visitorPreferredDisclosureLanguageMode", new J.StringValue(mode));
        channel = WireValues.Replace(channel, "visitorFallbackDisclosureLanguageBcp47", new J.StringValue(accepted.FallbackLanguageBcp47));
        snapshots.Replace(WireValues.Replace(snapshot, "channelDetails", channel), false);
        return new { preferredMode = mode, fallbackLanguageBcp47 = accepted.FallbackLanguageBcp47, hasBeenSynced = accepted.HasBeenSynced };
    });
    [HttpPost("host-setup")]
    public Task<IActionResult> RecheckHost() => ExecuteAsync(async () => { await EmptyBody().ConfigureAwait(false); return hostSetup.Read(); });
    [HttpGet("verification-file")]
    public Task<IActionResult> GetVerification() => Read(() => new { verificationFile = verification.Read(Origin) });
    [HttpPost("verification-file")]
    public Task<IActionResult> SetVerification() => Mutate(async () => { var fields = await BodyFields("verificationFileToken").ConfigureAwait(false); return new { verificationFile = verification.Configure(Origin, WireValues.Text(fields["verificationFileToken"])) }; });
    [HttpDelete("verification-file")]
    public Task<IActionResult> DeleteVerification() => Mutate(() => Task.FromResult(new { verificationFile = verification.Remove(Origin) }));
    [HttpPost("pull-synchronization/run")]
    public Task<IActionResult> RunPull() => ExecuteAsync(async () =>
    {
        await EmptyBody().ConfigureAwait(false); var result = await pulls.RunAsync(Token).ConfigureAwait(false); var status = result.Status;
        return new { status.EntryCount, status.LastPullSynchronizationStatus, status.NextPullSynchronizationAt, status.StoredContentCount, status.StoredContentSynchronizedAt, result.BatchId, result.Ok, result.Message };
    });
    [HttpGet("pull-synchronization/status")]
    public Task<IActionResult> GetPullStatus() => Read(pulls.ReadStatus);
    [HttpGet("raw-disclosures")]
    public Task<IActionResult> GetRaw() => Read(() => snapshots.ReadRaw() is { } raw ? WireValues.Json(raw) : WireValues.Json(WireValues.Encode(new { channelDetails = new { displayName = (string?)null, paths = new ChannelPaths("", "", "", "", "", ""), pushApiStatus = (string?)null }, configurations = new Dictionary<string, string>(), placements = new Dictionary<string, string>(), textTemplates = new Dictionary<string, string>(), pages = Array.Empty<string>() })));
    [HttpGet("content-overview")]
    public Task<IActionResult> GetContent() => Read(() => content.GetPage(VeraTagJsonDecoders.DecodeContentQuery(Request.Query)));
    [HttpGet("content-overview/page-urls")]
    public Task<IActionResult> GetPageUrls() => Read(() => new { pageUrls = content.PageUrls() });
    [HttpGet("render-script-sync/status")]
    public Task<IActionResult> GetRenderStatus() => Read(renderers.Status);
    [HttpPost("render-script-sync/pull")]
    public Task<IActionResult> RunRendererPull() => Mutate(async () => { await EmptyBody().ConfigureAwait(false); return await renderers.ReconcileAsync(Token).ConfigureAwait(false); });
    [HttpGet("push-api")]
    public Task<IActionResult> GetPush() => ExecuteAsync(async () => WireValues.Json(await push.ReadRemoteStatusAsync(ReceivingUrl, Token).ConfigureAwait(false)));
    [HttpPut("push-api")]
    public Task<IActionResult> ConfigurePush() => Mutate(async () => { await EmptyBody().ConfigureAwait(false); return WireValues.Json(await push.ConfigureAsync(ReceivingUrl, Token).ConfigureAwait(false)); });
    [HttpPatch("push-api/enabled")]
    public Task<IActionResult> TogglePush() => Mutate(async () => { var fields = await BodyFields("enabled").ConfigureAwait(false); return WireValues.Json(await push.SetEnabledAsync(ReceivingUrl, WireValues.Bool(fields["enabled"]), Token).ConfigureAwait(false)); });
    [HttpDelete("push-api")]
    public Task<IActionResult> DeletePush() => Mutate(async () => WireValues.Json(await push.RemoveAsync(ReceivingUrl, Token).ConfigureAwait(false)));
    [HttpGet("push-api/recent")]
    public Task<IActionResult> GetPushRecent([FromQuery] int pageNumber = 1, [FromQuery] int pageSize = 5) => Read(() => ContentOverviewService.Page(snapshots.History(), Math.Max(1, pageNumber), Math.Clamp(pageSize, 1, 200)));
    [HttpPost("unregister-from-channel")]
    public Task<IActionResult> Unregister() => Mutate(async () => { await EmptyBody().ConfigureAwait(false); return await reset.UnregisterAsync(Origin, Token).ConfigureAwait(false); });
}
