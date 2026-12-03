using System.Text.Json;
namespace Kladero.VeraTag.Umbraco.Features;

public sealed record PullStatusResponse(int? EntryCount, JsonElement LastPullSynchronizationStatus, string? NextPullSynchronizationAt, int StoredContentCount, string? StoredContentSynchronizedAt);
