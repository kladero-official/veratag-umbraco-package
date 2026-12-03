namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record IssueRecord(long? Id, string Reason, string Impact, string Message, DateTimeOffset? DetectedAt);
