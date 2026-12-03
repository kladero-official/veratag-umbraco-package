using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Storage;

public static class DictionaryGarbageCollector
{
    public static J.ObjectValue Collect(Snapshot before, J.ObjectValue updated)
    {
        var after = VeraTagJsonDecoders.DecodeSnapshot(VeraTagJsonCodec.Encode(updated));
        var oldConfigRefs = ContentRefs(before);
        var newConfigRefs = ContentRefs(after);
        var root = WireValues.Copy(updated);
        var configs = WireValues.Copy(root["configurations"]);
        foreach (var reference in oldConfigRefs.Except(newConfigRefs, StringComparer.Ordinal)) configs.Remove(reference);
        root["configurations"] = new J.ObjectValue(configs);
        var remaining = configs.Select(pair => VeraTagJsonDecoders.DecodeConfiguration(pair.Key, pair.Value)).ToArray();
        var oldPlacements = PlacementRefs(before.Configurations.Values);
        var newPlacements = PlacementRefs(remaining);
        var oldTemplates = TemplateRefs(before.Configurations.Values);
        var newTemplates = TemplateRefs(remaining);
        var placements = WireValues.Copy(root["placements"]);
        var templates = WireValues.Copy(root["textTemplates"]);
        foreach (var reference in oldPlacements.Except(newPlacements, StringComparer.Ordinal)) placements.Remove(reference);
        foreach (var reference in oldTemplates.Except(newTemplates, StringComparer.Ordinal)) templates.Remove(reference);
        root["placements"] = new J.ObjectValue(placements);
        root["textTemplates"] = new J.ObjectValue(templates);
        return new J.ObjectValue(root);
    }
    private static IEnumerable<string> ContentRefs(Snapshot snapshot) => snapshot.Pages.SelectMany(p => p.Content).Select(c => c.ConfigurationRef).OfType<string>().Distinct(StringComparer.Ordinal);
    private static IEnumerable<string> PlacementRefs(IEnumerable<ConfigurationRecord> configurations) => configurations.SelectMany(c => c.PlacementRefs).Distinct(StringComparer.Ordinal);
    private static IEnumerable<string> TemplateRefs(IEnumerable<ConfigurationRecord> configurations) => configurations.SelectMany(c => c.Slots.Values).SelectMany(l => l.Values).OfType<DisclosureSlotValue.TemplateRef>().Select(t => t.Ref).Distinct(StringComparer.Ordinal);
}
