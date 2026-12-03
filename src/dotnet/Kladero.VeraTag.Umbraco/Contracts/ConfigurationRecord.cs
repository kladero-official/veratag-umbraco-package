namespace Kladero.VeraTag.Umbraco.Contracts;

public sealed record ConfigurationRecord(
    string Ref, string Name, IReadOnlyList<string> PlacementRefs,
    IReadOnlyDictionary<string, IReadOnlyDictionary<string, DisclosureSlotValue>> Slots,
    IReadOnlyList<IssueRecord> Issues);
