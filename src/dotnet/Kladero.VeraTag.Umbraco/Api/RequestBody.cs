using Kladero.VeraTag.Umbraco.Decoding;
using Microsoft.AspNetCore.Http;

namespace Kladero.VeraTag.Umbraco.Api;

public static class RequestBody
{
    public static async Task<byte[]> ReadAsync(HttpRequest request, CancellationToken cancellationToken)
    {
        using var stream = new MemoryStream();
        var buffer = new byte[8192];
        while (true)
        {
            var length = await request.Body.ReadAsync(buffer.AsMemory(), cancellationToken).ConfigureAwait(false);
            if (length == 0) return stream.ToArray();
            if (stream.Length + length > VeraTagJsonDecoders.MaximumPayloadBytes) throw WireValues.Invalid("Request body exceeds the allowed size.");
            await stream.WriteAsync(buffer.AsMemory(0, length), cancellationToken).ConfigureAwait(false);
        }
    }
}
