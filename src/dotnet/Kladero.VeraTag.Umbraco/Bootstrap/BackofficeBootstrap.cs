namespace Kladero.VeraTag.Umbraco.Bootstrap;

public sealed record BackofficeBootstrap(string CmsDisplayName, string ExtensionKind, string CurrentPage, string CurrentUserDisplayName, string UserLanguage, string RestApiBaseUrl, string AssetBaseUrl, string IconsBaseUrl, string ChannelDashboardUrl, string SettingsPageUrl, string WordmarkUrl, BootstrapStatusIcons StatusIcons, BootstrapFormIcons FormIcons);
