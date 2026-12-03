namespace Kladero.VeraTag.Umbraco.Features;

public sealed record PullRunResult(PullStatusResponse Status, long? BatchId, bool Ok, string Message);
