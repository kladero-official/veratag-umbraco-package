using System.Security.Cryptography;
using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Settings;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class PushApiConfigurationService(BackendGateway backend, VeraTagEndpoints endpoints, ConnectionState state)
{
    public J.ObjectValue Status(string receivingUrl)
    {
        var result = state.Read("push-status") is J.ObjectValue value ? WireValues.Copy(value) : WireValues.Copy(WireValues.Encode(new { configured = false, enabled = false, endpointUrl = (string?)null, hasCredential = false, secretStub = (string?)null, lastPushAttemptAt = (string?)null, lastPushAttemptStatus = (string?)null, lastPushAttemptStatusMessage = (string?)null, lastSuccessfulPushAt = (string?)null, lastSuccessfulPushMessage = (string?)null }));
        result["receivingUrl"] = new J.StringValue(receivingUrl);
        result["hasCredential"] = new J.BooleanValue(state.PushSecret.Length > 0);
        return new J.ObjectValue(result);
    }

    public async Task<J.ObjectValue> ReadRemoteStatusAsync(string receivingUrl, CancellationToken cancellationToken)
    {
        if (state.ApiKey.Length == 0) return Status(receivingUrl);
        var response = await backend.SendAsync(HttpMethod.Get, endpoints.GetPushConfigurationUri(), cancellationToken).ConfigureAwait(false);
        return WireValues.Replace(DecodeStatus(response), "receivingUrl", new J.StringValue(receivingUrl));
    }

    public async Task<J.ObjectValue> ConfigureAsync(string receivingUrl, CancellationToken cancellationToken)
    {
        if (!Uri.TryCreate(receivingUrl, UriKind.Absolute, out var uri) || uri.Scheme != Uri.UriSchemeHttps) throw WireValues.Invalid("The push receiving URL must use HTTPS.");
        var secret = Convert.ToBase64String(RandomNumberGenerator.GetBytes(32)).TrimEnd('=').Replace('+', '-').Replace('/', '_');
        var response = await backend.SendJsonAsync(HttpMethod.Put, endpoints.GetPushConfigurationUri(), new { endpointUrl = receivingUrl, secret }, cancellationToken).ConfigureAwait(false);
        var status = DecodeStatus(response);
        if (!WireValues.Bool(status.Properties["configured"])) throw WireValues.Invalid("Backend did not register the push receiver.");
        state.SavePushSecret(secret);
        state.SaveRaw("push-status", status);
        return Status(receivingUrl);
    }

    public async Task<J.ObjectValue> SetEnabledAsync(string receivingUrl, bool enabled, CancellationToken cancellationToken)
    {
        if (state.PushSecret.Length == 0) throw WireValues.Invalid("Configure push receiving first.");
        var response = await backend.SendJsonAsync(HttpMethod.Patch, endpoints.GetPushEnabledUri(), new { enabled }, cancellationToken).ConfigureAwait(false);
        state.SaveRaw("push-status", DecodeStatus(response));
        return Status(receivingUrl);
    }

    public async Task<J.ObjectValue> RemoveAsync(string receivingUrl, CancellationToken cancellationToken)
    {
        if (state.ApiKey.Length > 0)
        {
            var response = await backend.SendAsync(HttpMethod.Delete, endpoints.GetPushConfigurationUri(), cancellationToken).ConfigureAwait(false);
            state.SaveRaw("push-status", DecodeStatus(response));
        }
        state.SavePushSecret(string.Empty);
        return Status(receivingUrl);
    }

    private static J.ObjectValue DecodeStatus(BackendResponse response)
    {
        var obj = WireValues.Object(VeraTagJsonCodec.Decode(response.Bytes.Span));
        var p = obj.Properties;
        foreach (var key in new[] { "configured", "enabled", "hasCredential" })
            if (!p.TryGetValue(key, out var value) || value is not J.BooleanValue) throw WireValues.Invalid("Invalid push status: " + key);
        foreach (var key in new[] { "endpointUrl", "secretStub", "lastPushAttemptAt", "lastPushAttemptStatus", "lastPushAttemptStatusMessage", "lastSuccessfulPushAt", "lastSuccessfulPushMessage" })
            if (!p.TryGetValue(key, out var value) || value is not (J.StringValue or J.NullValue)) throw WireValues.Invalid("Invalid push status: " + key);
        // Copy only the public status contract; no credential can be persisted in an unrecognized response field.
        return new J.ObjectValue(p.Where(pair => pair.Key is "configured" or "enabled" or "hasCredential" or "endpointUrl" or "secretStub" or "lastPushAttemptAt" or "lastPushAttemptStatus" or "lastPushAttemptStatusMessage" or "lastSuccessfulPushAt" or "lastSuccessfulPushMessage"));
    }
}
