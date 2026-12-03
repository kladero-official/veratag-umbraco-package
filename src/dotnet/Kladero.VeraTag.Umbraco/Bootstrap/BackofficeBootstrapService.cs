using Kladero.VeraTag.Umbraco.Storage;
using Kladero.VeraTag.Umbraco.Decoding;
using Microsoft.AspNetCore.Http;
using System.Globalization;

namespace Kladero.VeraTag.Umbraco.Bootstrap;

public sealed class BackofficeBootstrapService(VeraTagRepositories snapshots)
{
    public string DashboardUrl()
    {
        var baseUri = new Uri(GeneratedBuildConfig.DashboardBaseUrl);
        var path = snapshots.Read()?.Channel.Paths.ChannelDashboardPath;
        if (string.IsNullOrEmpty(path)) return baseUri.AbsoluteUri;
        return new Uri(baseUri.AbsoluteUri.TrimEnd('/') + "/" + path.TrimStart('/')).AbsoluteUri;
    }
    public BackofficeBootstrap Create(HttpContext context, string page, string displayName, string language)
    {
        if (page is not ("general" or "disclosures" or "synchronization" or "settings")) throw WireValues.Invalid("Invalid administration page.");
        const string asset = "/App_Plugins/VeraTag/assets/";
        const string icons = asset + "icons/";
        return new BackofficeBootstrap("Umbraco", "package", page, displayName, language, "/umbraco/management/api/v1/veratag/", asset, icons, DashboardUrl(), "/umbraco/section/veratag/dashboard/settings", asset + "logos/veratag/vera-tag-wordmark.svg", new BootstrapStatusIcons(icons + "l/circle-check-big.svg", icons + "l/circle-x.svg"), new BootstrapFormIcons(icons + "l/chevron-right.svg", icons + "l/server.svg", icons + "l/user-round.svg"));
    }
}
