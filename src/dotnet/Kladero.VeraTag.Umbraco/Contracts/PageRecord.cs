namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record PageRecord(string PageUrl, IReadOnlyList<ContentRecord> Content);
