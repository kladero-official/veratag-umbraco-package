using Kladero.VeraTag.Umbraco.Bootstrap;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Errors;

namespace Kladero.VeraTag.Umbraco.Backend;

public sealed class VeraTagEndpoints
{
    private static Uri Endpoint(string suffix) => new(GeneratedBuildConfig.BackendBaseUrl + "/cms-integrations/" + suffix, UriKind.Absolute);

    public Uri GetPullUri() => Endpoint("pull-synchronization");
    public Uri GetPushConfigurationUri() => Endpoint("push-api");
    public Uri GetPushEnabledUri() => Endpoint("push-api/enabled");
    public Uri GetRenderScriptUri(string version)
    {
        if (!RendererRequirement.IsValidVersion(version)) throw new VeraTagError(VeraTagErrorCode.BackendProtocolError, 400, "Invalid renderer release version.", "protocol", "version");
        return Endpoint("render-script?version=" + Uri.EscapeDataString(version));
    }
    public Uri GetLanguageSettingsUri() => Endpoint("visitor-disclosure-language-settings");

    public bool IsRendererRequest(BackendRequest request)
    {
        if (request.Method != HttpMethod.Get || !request.Uri.IsAbsoluteUri || !request.Uri.Query.StartsWith("?version=", StringComparison.Ordinal)) return false;
        var version = Uri.UnescapeDataString(request.Uri.Query[9..]);
        return RendererRequirement.IsValidVersion(version) && Same(request.Uri, GetRenderScriptUri(version));
    }

    public bool IsAllowed(BackendRequest request)
    {
        if (!request.Uri.IsAbsoluteUri || request.Uri.Scheme != Uri.UriSchemeHttps || !string.IsNullOrEmpty(request.Uri.UserInfo) || !string.IsNullOrEmpty(request.Uri.Fragment)) return false;
        return (request.Method == HttpMethod.Get && Same(request.Uri, GetPullUri())) ||
            ((request.Method == HttpMethod.Get || request.Method == HttpMethod.Put || request.Method == HttpMethod.Delete) && Same(request.Uri, GetPushConfigurationUri())) ||
            (request.Method == HttpMethod.Patch && Same(request.Uri, GetPushEnabledUri())) ||
            (request.Method == HttpMethod.Put && Same(request.Uri, GetLanguageSettingsUri())) || IsRendererRequest(request);
    }

    private static bool Same(Uri actual, Uri expected) => string.Equals(actual.AbsoluteUri, expected.AbsoluteUri, StringComparison.Ordinal);
}
