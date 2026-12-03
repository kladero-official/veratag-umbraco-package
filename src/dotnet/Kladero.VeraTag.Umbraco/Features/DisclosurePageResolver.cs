namespace Kladero.VeraTag.Umbraco.Features;

public sealed class DisclosurePageResolver
{
    public Uri BuildPublicPageUri(Uri siteUri, Uri requestUri)
    {
        ValidateHttpUri(siteUri);
        ValidateHttpUri(requestUri);
        // The configured site supplies the public origin; the path already includes the path base.
        return new Uri(siteUri.GetLeftPart(UriPartial.Authority) + requestUri.PathAndQuery, UriKind.Absolute);
    }

    public IReadOnlyList<string> BuildCandidates(Uri requestedPageUri)
    {
        ValidateHttpUri(requestedPageUri);
        return Array.AsReadOnly(new[] { NormalizeAbsolute(requestedPageUri), NormalizePath(requestedPageUri.AbsolutePath) });
    }

    public string NormalizeStoredPage(string value)
    {
        var trimmed = value.Trim();
        if (trimmed.Length == 0) return string.Empty;
        if (trimmed.StartsWith("//", StringComparison.Ordinal)) trimmed = "http:" + trimmed;
        if (Uri.TryCreate(trimmed, UriKind.Absolute, out var uri) && (uri.Scheme == Uri.UriSchemeHttp || uri.Scheme == Uri.UriSchemeHttps))
            return string.IsNullOrEmpty(uri.UserInfo) ? NormalizeAbsolute(uri) : string.Empty;
        var path = trimmed.Split('?', '#')[0];
        return path.Length == 0 ? string.Empty : NormalizePath(path);
    }

    private static string NormalizeAbsolute(Uri uri) => (uri.GetLeftPart(UriPartial.Authority) + uri.AbsolutePath).TrimEnd('/');

    private static string NormalizePath(string path)
    {
        var normalized = path.TrimEnd('/', '\\');
        return normalized.Length == 0 ? "/" : normalized;
    }

    private static void ValidateHttpUri(Uri uri)
    {
        ArgumentNullException.ThrowIfNull(uri);
        if (!uri.IsAbsoluteUri || (uri.Scheme != Uri.UriSchemeHttp && uri.Scheme != Uri.UriSchemeHttps) || !string.IsNullOrEmpty(uri.UserInfo))
            throw new ArgumentException("Expected an absolute HTTP page URL without user information.", nameof(uri));
    }
}
