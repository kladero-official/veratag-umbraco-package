namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record RendererFetchStatus(
    string FileName, string RequiredVersion, string? CachedVersion,
    bool LastFetchOk, string? LastFetchErrorMessage, DateTimeOffset? LastFetchAt);
