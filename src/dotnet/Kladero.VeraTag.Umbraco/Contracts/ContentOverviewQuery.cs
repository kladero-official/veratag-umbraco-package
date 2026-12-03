namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ContentOverviewQuery(string SearchText, IReadOnlyList<string> ContentTypes,
    IReadOnlyList<string> DisclosureTypes, IReadOnlyList<string> PageUrls, bool? IsDisclosed,
    IReadOnlyList<string> IssueImpacts, ContentSortField? SortBy, SortDirection SortDir, int PageNumber, int PageSize);
