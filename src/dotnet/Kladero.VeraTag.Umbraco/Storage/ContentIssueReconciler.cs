using Kladero.VeraTag.Umbraco.Contracts;
namespace Kladero.VeraTag.Umbraco.Storage;

public static class ContentIssueReconciler
{
    public static IReadOnlyList<IssueRecord> Resolve(Snapshot snapshot, ContentRecord item)
    {
        var issues = item.Issues.ToList();
        if (item.ConfigurationRef is null || !snapshot.Configurations.TryGetValue(item.ConfigurationRef, out var configuration)) return issues;
        issues.AddRange(configuration.Issues);
        foreach (var reference in configuration.PlacementRefs.Distinct(StringComparer.Ordinal))
            if (snapshot.Placements.TryGetValue(reference, out var placement)) issues.AddRange(placement.Issues);
        foreach (var reference in configuration.Slots.Values.SelectMany(languages => languages.Values).OfType<DisclosureSlotValue.TemplateRef>().Select(slot => slot.Ref).Distinct(StringComparer.Ordinal))
            if (snapshot.TextTemplates.TryGetValue(reference, out var template)) issues.AddRange(template.Issues);
        return issues;
    }
}
