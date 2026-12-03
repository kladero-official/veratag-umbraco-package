namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record PlacementRecord(
    string Ref, string Name, string SchemaName, string SchemaVersion,
    RendererRequirement Renderer, VeraTagJsonValue RawParams,
    IReadOnlyDictionary<string, string> SlotBindings,
    IReadOnlyList<IssueRecord> Issues);
