namespace Kladero.VeraTag.Umbraco.Features;

public sealed record VerificationFileState(bool Exists, string Token, string Url);
