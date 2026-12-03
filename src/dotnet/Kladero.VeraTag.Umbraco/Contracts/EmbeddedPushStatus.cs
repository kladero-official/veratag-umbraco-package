namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record EmbeddedPushStatus(
    bool Configured, bool Enabled, bool HasSecret, string? SecretStub,
    DateTimeOffset? LastPushAttemptAt, PushAttemptStatus? LastPushAttemptStatus,
    string? LastPushAttemptStatusMessage, DateTimeOffset? LastSuccessfulPushAt,
    string? LastSuccessfulPushMessage);
