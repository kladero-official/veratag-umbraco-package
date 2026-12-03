namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record Snapshot(
    ChannelDetails Channel, IReadOnlyDictionary<string, ConfigurationRecord> Configurations,
    IReadOnlyDictionary<string, PlacementRecord> Placements,
    IReadOnlyDictionary<string, TextTemplateRecord> TextTemplates,
    IReadOnlyList<PageRecord> Pages);
