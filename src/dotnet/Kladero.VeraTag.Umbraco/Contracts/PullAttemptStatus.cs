namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record PullAttemptStatus(
    bool Ok, int HttpResponseCode, string HttpStatusText, string Message,
    SyncStatusSource StatusSource, int? ReceivedDisclosureEntryCount, DateTimeOffset UpdatedAt);
