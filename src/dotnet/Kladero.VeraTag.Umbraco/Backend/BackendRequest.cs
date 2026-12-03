namespace Kladero.VeraTag.Umbraco.Backend;

public sealed record BackendRequest(HttpMethod Method, Uri Uri, string ApiKey, ReadOnlyMemory<byte>? Content);
