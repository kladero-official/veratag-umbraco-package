namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ChannelDetails(string? DisplayName, ChannelPaths Paths, ChannelLanguageSettings LanguageSettings, EmbeddedPushStatus? PushStatus);
