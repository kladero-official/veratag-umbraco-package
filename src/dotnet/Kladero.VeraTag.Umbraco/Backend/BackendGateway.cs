using System.Text.Json;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;

namespace Kladero.VeraTag.Umbraco.Backend;

public sealed class BackendGateway(VeraTagHttpClient client, BackendErrorDescriber errors, ConnectionState state
    )
{
    public async Task<BackendResponse> SendAsync(HttpMethod method, Uri uri, CancellationToken cancellationToken, byte[]? body = null)
    {
        var response = await SendRawAsync(method, uri, cancellationToken, body).ConfigureAwait(false);
        if (!response.IsSuccessful) throw errors.Describe(response, uri.AbsolutePath);
        return response;
    }

    public async Task<BackendResponse> SendRawAsync(HttpMethod method, Uri uri, CancellationToken cancellationToken, byte[]? body = null)
    {
        var key = state.ApiKey;
        if (key.Length == 0) throw WireValues.Invalid("Configure a channel API key first.");
        var request = new BackendRequest(method, uri, key, body is null ? null : new ReadOnlyMemory<byte>(body));
        BackendResponse response;
            response = await client.SendAsync(request, cancellationToken).ConfigureAwait(false);
        return response;
    }

    public async Task<(string Status, string? Message)> CompatibilityAsync(Uri uri, CancellationToken cancellationToken)
    {
        if (state.ApiKey.Length == 0) return ("ok", null);
        try
        {
            var response = await SendRawAsync(HttpMethod.Get, uri, cancellationToken).ConfigureAwait(false);
            return VeraTagJsonDecoders.DecodeCompatibility(response.Bytes.Span);
        }
        catch (VeraTagError)
        {
            // Compatibility is independent of transport errors, which the actual request reports.
            return ("ok", null);
        }
    }

    public Task<BackendResponse> SendJsonAsync<T>(HttpMethod method, Uri uri, T body, CancellationToken cancellationToken) => SendAsync(method, uri, cancellationToken, JsonSerializer.SerializeToUtf8Bytes(body, WireValues.Options));
}
