namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ContentRecord(
    string ContentId, string ContentType, string ContentHtmlTag,
    VeraTagJsonValue ContentDisplay, string? DisclosureType,
    string? ConfigurationRef, bool? ShouldBeDisclosed,
    IReadOnlyList<IssueRecord> Issues);
