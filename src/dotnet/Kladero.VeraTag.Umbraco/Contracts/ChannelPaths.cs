namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ChannelPaths(
    string ChannelDashboardPath,
    string ChannelDisclosureConfigurationsPath,
    string ChannelDisclosureTextTemplatesPath,
    string ChannelDisclosurePlacementsPath,
    string ChannelContentManagementPath,
    string ChannelSettingsPath);
