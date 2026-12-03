namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ChannelLanguageSettings(VisitorMode PreferredMode, string FallbackLanguageBcp47, bool HasBeenSynced);
