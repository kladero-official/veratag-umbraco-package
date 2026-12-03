using System.Net;

namespace Kladero.VeraTag.Umbraco.Backend;

public sealed record BackendResponse(HttpStatusCode StatusCode, string StatusText, string? MediaType, ReadOnlyMemory<byte> Bytes)
{
    public bool IsSuccessful => (int)StatusCode is >= 200 and < 300;
}
