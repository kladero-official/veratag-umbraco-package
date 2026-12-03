using System.Net.Http.Headers;
using System.Security.Cryptography.X509Certificates;
using System.Buffers;
using System.Text;
using Kladero.VeraTag.Umbraco.Bootstrap;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;

namespace Kladero.VeraTag.Umbraco.Backend;

public sealed class VeraTagHttpClient : IDisposable
{
    private readonly HttpClient client = new(CreateHandler()) { Timeout = TimeSpan.FromSeconds(20) };
    private readonly VeraTagEndpoints endpoints = new();

    private static SocketsHttpHandler CreateHandler()
    {
        var handler = new SocketsHttpHandler { AllowAutoRedirect = false };
        handler.SslOptions.CertificateRevocationCheckMode = X509RevocationMode.Online;
        return handler;
    }


    public async Task<BackendResponse> SendAsync(BackendRequest request, CancellationToken cancellationToken)
    {
        ValidateRequest(request);
        using var message = new HttpRequestMessage(request.Method, request.Uri);
        message.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", request.ApiKey.Trim());
        message.Headers.Add("X-Cms-Plugin-Channel-Type", "channel:type:cms:umbraco");
        message.Headers.Add("X-Cms-Plugin-Version", GeneratedBuildConfig.ReleaseVersion);
        if (request.Content is { } content)
        {
            message.Content = new ByteArrayContent(content.ToArray());
            message.Content.Headers.ContentType = new MediaTypeHeaderValue("application/json");
        }
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(TimeSpan.FromSeconds(20));
        try
        {
            using var response = await client.SendAsync(message, HttpCompletionOption.ResponseHeadersRead, timeout.Token).ConfigureAwait(false);
            using var stream = await response.Content.ReadAsStreamAsync(timeout.Token).ConfigureAwait(false);
            using var result = new MemoryStream();
            var buffer = new byte[8192];
            var limit = endpoints.IsRendererRequest(request) ? MaximumRendererBytes : VeraTagJsonDecoders.MaximumPayloadBytes;
            while (true)
            {
                var length = await stream.ReadAsync(buffer.AsMemory(), timeout.Token).ConfigureAwait(false);
                if (length == 0) break;
                if (result.Length + length > limit) throw new VeraTagError(VeraTagErrorCode.BackendPayloadError, 502, "Backend response exceeds the permitted size.", "payload", "response");
                await result.WriteAsync(buffer.AsMemory(0, length), timeout.Token).ConfigureAwait(false);
            }
            return ValidateResponse(request, new BackendResponse(response.StatusCode, response.ReasonPhrase ?? string.Empty, response.Content.Headers.ContentType?.MediaType, result.ToArray()));
        }
        catch (HttpRequestException)
        {
            throw new VeraTagError(VeraTagErrorCode.BackendTransportError, 502, "Could not reach the vera[tag] service.", "transport", "response");
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw new VeraTagError(VeraTagErrorCode.BackendTransportError, 504, "The vera[tag] service did not respond within 20 seconds.", "transport", "response");
        }
        catch (IOException)
        {
            throw new VeraTagError(VeraTagErrorCode.BackendTransportError, 502, "Could not read the vera[tag] response.", "transport", "response");
        }
    }

    private const int MaximumRendererBytes = 1024 * 1024;

    private void ValidateRequest(BackendRequest request)
    {
        if (!endpoints.IsAllowed(request))
            throw new VeraTagError(VeraTagErrorCode.BackendProtocolError, 502, "Backend URL is not allowed.", "protocol", "uri");
        var key = request.ApiKey.Trim();
        if (key.Length == 0 || key.Any(character => char.IsWhiteSpace(character) || char.IsControl(character)))
            throw new VeraTagError(VeraTagErrorCode.BackendProtocolError, 400, "A valid channel key is required.", "protocol", "apiKey");
    }

    private BackendResponse ValidateResponse(BackendRequest request, BackendResponse response)
    {
        if (!endpoints.IsRendererRequest(request) || !response.IsSuccessful) return response;
        if (response.Bytes.Length > MaximumRendererBytes)
            throw InvalidRenderer("Render script response exceeds the maximum permitted size.");
        if (!string.Equals(response.MediaType, "application/javascript", StringComparison.OrdinalIgnoreCase) &&
            !string.Equals(response.MediaType, "text/javascript", StringComparison.OrdinalIgnoreCase))
            throw InvalidRenderer("Backend renderer response is not JavaScript.");
        var containsCode = false;
        for (var remaining = response.Bytes.Span; !remaining.IsEmpty;)
        {
            if (Rune.DecodeFromUtf8(remaining, out var rune, out var consumed) != OperationStatus.Done || rune.Value == 0)
                throw InvalidRenderer("Backend renderer response is not valid UTF-8 JavaScript text.");
            if (!Rune.IsWhiteSpace(rune) && rune.Value != 0xFEFF) containsCode = true;
            remaining = remaining[consumed..];
        }
        if (!containsCode) throw InvalidRenderer("Backend response body is empty.");
        return response;
    }

    private static VeraTagError InvalidRenderer(string message) => new(VeraTagErrorCode.BackendPayloadError, 502, message, "payload", "renderScript");

    public void Dispose() => client.Dispose();
}
