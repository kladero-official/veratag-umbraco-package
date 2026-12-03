using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Kladero.VeraTag.Umbraco.Storage;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class PullSynchronizationService(BackendGateway backend, VeraTagEndpoints endpoints, ConnectionState state, VeraTagRepositories snapshots, RenderScriptCache renderers, MutationGate gate, BackendErrorDescriber errors)
{
    public static readonly TimeSpan Interval = TimeSpan.FromMinutes(45);
    public PullStatusResponse ReadStatus()
    {
        var snapshot = snapshots.Read();
        var count = snapshot?.Pages.Sum(page => page.Content.Count) ?? 0;
        var last = state.Read("pull-status") is { } saved ? WireValues.Json(saved) : WireValues.Json(WireValues.Encode(new { httpResponseCode = 0, httpStatusText = "", message = "", ok = false, receivedDisclosureEntryCount = (int?)null, statusSource = "local-plugin", updated_at = "" }));
        var due = state.ReadText("next-pull-at");
        var fetched = state.ReadText("last-pull-at");
        return new PullStatusResponse(snapshot is null ? null : count, last, state.ApiKey.Length == 0 || due.Length == 0 ? null : due, count, fetched.Length == 0 ? null : fetched);
    }

    public Task<PullRunResult> RunAsync(CancellationToken cancellationToken) => gate.RunAsync(() => RunCoreAsync(cancellationToken), cancellationToken);

    public Task<PullRunResult?> SaveKeyAndPullAsync(string? newApiKey,
        CancellationToken cancellationToken) => gate.RunAsync<PullRunResult?>(async () =>
    {
        var changed = newApiKey is not null && newApiKey != state.ApiKey;
        if (newApiKey is not null)
        {
            if (newApiKey.Any(c => char.IsWhiteSpace(c) || char.IsControl(c))) throw WireValues.Invalid("Invalid channel API key.");
            state.SaveApiKey(newApiKey);
        }
        return changed && state.ApiKey.Length > 0 ? await RunCoreAsync(cancellationToken).ConfigureAwait(false) : null;
    }, cancellationToken);

    public Task<bool> RunIfDueAsync(CancellationToken cancellationToken) => gate.RunAsync(async () =>
    {
        if (state.ApiKey.Length == 0) return false;
        var next = state.ReadText("next-pull-at");
        if (next.Length > 0 && DateTimeOffset.Parse(next, System.Globalization.CultureInfo.InvariantCulture) > DateTimeOffset.UtcNow) return false;
        await RunCoreAsync(cancellationToken).ConfigureAwait(false);
        return true;
    }, cancellationToken);

    private async Task<PullRunResult> RunCoreAsync(CancellationToken cancellationToken)
    {
        if (state.ApiKey.Length == 0) throw WireValues.Invalid("Configure a channel API key first.");
        long? batch = null;
        bool ok;
        string message;
        int? count = null;
        int code = 0;
        string statusText = "";
        string source = "local-plugin";
        try
        {
            var response = await backend.SendRawAsync(HttpMethod.Get, endpoints.GetPullUri(), cancellationToken).ConfigureAwait(false);
            code = (int)response.StatusCode;
            statusText = response.StatusText;
            source = "remote-backend-response";
            if (!response.IsSuccessful) throw errors.Describe(response, endpoints.GetPullUri().AbsolutePath);
            var raw = WireValues.Object(VeraTagJsonCodec.Decode(response.Bytes.Span));
            var snapshot = VeraTagJsonDecoders.DecodeSnapshot(response.Bytes.Span);
            count = snapshot.Pages.Sum(page => page.Content.Count);
            batch = snapshots.Replace(raw, true);
            state.SetFlag("connected", true);
            ok = true;
            message = "Pull synchronization succeeded.";
        }
        catch (VeraTagError error)
        {
            ok = false;
            message = error.SafeMessage;
            source = error.Code == VeraTagErrorCode.BackendProtocolError ? "remote-http-protocol" : source;
        }
        var now = DateTimeOffset.UtcNow;
        state.Save("pull-status", new { httpResponseCode = code, httpStatusText = statusText, message, ok, receivedDisclosureEntryCount = count, statusSource = source, updated_at = now.ToString("O") });
        state.SetText("next-pull-at", now.Add(Interval).ToString("O"));
        if (ok) await renderers.ReconcileAsync(cancellationToken).ConfigureAwait(false);
        return new PullRunResult(ReadStatus(), batch, ok, message);
    }
}
