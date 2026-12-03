using System.Text.Json;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Storage;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class ContentOverviewService(VeraTagRepositories snapshots)
{
    public ContentPageResponse<ContentOverviewEntry> GetPage(ContentOverviewQuery query)
    {
        var snapshot = snapshots.Read();
        if (snapshot is null) return Page<ContentOverviewEntry>([], query.PageNumber, query.PageSize);
        var rows = snapshot.Pages.SelectMany(page => page.Content.Select((item, index) => new ContentOverviewEntry(
            item.ContentId, page.PageUrl, item.ContentType, item.ContentHtmlTag, WireValues.Json(item.ContentDisplay), item.DisclosureType,
            item.ConfigurationRef, item.ConfigurationRef is not null && snapshot.Configurations.TryGetValue(item.ConfigurationRef, out var config) ? config.Name : null,
            item.ShouldBeDisclosed, ContentIssueReconciler.Resolve(snapshot, item), index))).ToArray();
        var filtered = rows.Where(row => (query.ContentTypes.Count == 0 || query.ContentTypes.Contains(row.ContentType)) &&
            (query.DisclosureTypes.Count == 0 || row.DisclosureType is not null && query.DisclosureTypes.Contains(row.DisclosureType)) &&
            (query.PageUrls.Count == 0 || query.PageUrls.Contains(row.PageUrl)) &&
            (query.IsDisclosed is null || query.IsDisclosed == row.IsDisclosed) &&
            (query.IssueImpacts.Count == 0 || row.Issues.Any(issue => query.IssueImpacts.Contains(issue.Impact))) &&
            (query.SearchText.Length == 0 || string.Join(" ", row.PageUrl, row.ContentDisplay.GetRawText(), row.ConfigurationName, row.ContentType, row.DisclosureType).Contains(query.SearchText, StringComparison.OrdinalIgnoreCase)));
        string? Sort(ContentOverviewEntry row) => query.SortBy switch { ContentSortField.ContentType => row.ContentType, ContentSortField.DisclosureType => row.DisclosureType, ContentSortField.PageUrl => row.PageUrl, _ => null };
        var sorted = query.SortBy is null or ContentSortField.AddedOrder
            ? (query.SortDir == SortDirection.Asc ? filtered : filtered.Reverse())
            : (query.SortDir == SortDirection.Asc ? filtered.OrderBy(Sort, StringComparer.Ordinal).ThenBy(r => r.Id, StringComparer.Ordinal) : filtered.OrderByDescending(Sort, StringComparer.Ordinal).ThenBy(r => r.Id, StringComparer.Ordinal));
        return Page(sorted.ToArray(), query.PageNumber, query.PageSize);
    }

    public IReadOnlyList<PageUrlOption> PageUrls() => snapshots.Read()?.Pages.Select(page => new PageUrlOption(page.PageUrl, page.Content.Count)).OrderBy(p => p.PageUrl, StringComparer.Ordinal).ToArray() ?? [];

    public static ContentPageResponse<T> Page<T>(IReadOnlyList<T> rows, int pageNumber, int pageSize)
    {
        var total = rows.Count;
        var pages = (int)Math.Ceiling((double)total / pageSize);
        var index = pageNumber - 1;
        var offset = (long)index * pageSize;
        T[] content = offset >= total ? [] : rows.Skip((int)offset).Take(pageSize).ToArray();
        return new ContentPageResponse<T>(content, pages, total, index, pageSize, index == 0, index >= pages - 1, content.Length, content.Length == 0);
    }
}
