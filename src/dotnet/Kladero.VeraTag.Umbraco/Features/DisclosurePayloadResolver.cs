using System.Globalization;
using Kladero.VeraTag.Umbraco.Contracts;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class DisclosurePayloadResolver(DisclosurePageResolver pages, LanguageResolutionService languages)
{
    public FrontendDisclosureResult Resolve(Snapshot snapshot, Uri siteUri, Uri pageUri, string? acceptLanguage, string? publishedCulture)
    {
        var publicPageUri = pages.BuildPublicPageUri(siteUri, pageUri);
        var candidates = pages.BuildCandidates(publicPageUri);
        var languageCandidates = languages.ResolveLanguageCandidates(acceptLanguage, publishedCulture, snapshot.Channel.LanguageSettings.PreferredMode);
        var records = new List<J>();
        var renderers = new Dictionary<string, RendererRequirement>(StringComparer.Ordinal);
        foreach (var page in snapshot.Pages)
        {
            if (!candidates.Contains(pages.NormalizeStoredPage(page.PageUrl), StringComparer.Ordinal)) continue;
            foreach (var content in page.Content)
            {
                if (content.ShouldBeDisclosed != true || string.IsNullOrWhiteSpace(content.DisclosureType) || string.IsNullOrWhiteSpace(content.ContentId) || string.IsNullOrWhiteSpace(content.ContentType) || string.IsNullOrWhiteSpace(content.ContentHtmlTag) || content.ConfigurationRef is null || !snapshot.Configurations.TryGetValue(content.ConfigurationRef, out var config)) continue;
                var slots = ResolveSlots(config, snapshot.TextTemplates);
                var texts = slots.ToDictionary(pair => pair.Key, pair => new ResolvedDisclosureTexts(Slot(pair.Value, "disclosure_acronym"), Slot(pair.Value, "disclosure_label"), Slot(pair.Value, "disclosure_message")), StringComparer.Ordinal);
                var selectedLanguage = languages.SelectUsableLanguage(texts, languageCandidates, snapshot.Channel.LanguageSettings.FallbackLanguageBcp47);
                if (selectedLanguage is null) continue;
                var selectedSlots = slots[selectedLanguage];
                var disclosureTexts = texts[selectedLanguage];
                var placements = new List<J>();
                foreach (var reference in config.PlacementRefs)
                {
                    if (!snapshot.Placements.TryGetValue(reference, out var placement)) continue;
                    if (string.IsNullOrWhiteSpace(placement.Name) || string.IsNullOrWhiteSpace(placement.SchemaName) || string.IsNullOrWhiteSpace(placement.SchemaVersion) || placement.RawParams is not J.ObjectValue parameters || placement.SlotBindings.Any(binding => !string.IsNullOrWhiteSpace(binding.Key) && (!selectedSlots.TryGetValue(binding.Value, out var value) || string.IsNullOrWhiteSpace(value)))) continue;
                    J.ObjectValue? resolved = parameters;
                    foreach (var binding in placement.SlotBindings)
                    {
                        if (resolved is null) break;
                        if (string.IsNullOrWhiteSpace(binding.Key)) continue;
                        resolved = SetObjectAtPath(resolved, binding.Key.Split('.'), 0, selectedSlots[binding.Value]);
                    }
                    if (resolved is null) continue;
                    // A page loads each renderer filename once, using the first selected requirement.
                    renderers.TryAdd(placement.Renderer.FileName, placement.Renderer);
                    placements.Add(Object(("placementName", Text(placement.Name)), ("placementConfigSchema", Object(("schemaName", Text(placement.SchemaName)), ("schemaVersion", Text(placement.SchemaVersion)))), ("params", RestoreRendererObjectShapes(resolved))));
                }
                if (placements.Count == 0) continue;
                records.Add(Object(("contentIdentification", Object(("contentId", Text(content.ContentId)), ("contentType", Text(content.ContentType)), ("contentHtmlTag", Text(content.ContentHtmlTag)))), ("disclosure", Object(("type", Text(content.DisclosureType)), ("disclosureInformation", Object(("disclosureAcronym", Text(disclosureTexts.Acronym.Trim())), ("disclosureLabel", Text(disclosureTexts.Label.Trim())), ("disclosureGeneralMessage", Text(disclosureTexts.Message.Trim())), ("disclosureLanguage", Text(selectedLanguage)))), ("disclosurePlacements", new J.ArrayValue(placements))))));
            }
        }
        if (records.Count == 0) return new FrontendDisclosureResult(null, Array.Empty<RendererRequirement>());
        return new FrontendDisclosureResult(Object(("site", Text(siteUri.AbsoluteUri.TrimEnd('/'))), ("page", Text(publicPageUri.GetLeftPart(UriPartial.Query))), ("contentRecords", new J.ArrayValue(records))), Array.AsReadOnly(renderers.Values.ToArray()));
    }

    private static Dictionary<string, Dictionary<string, string>> ResolveSlots(ConfigurationRecord config, IReadOnlyDictionary<string, TextTemplateRecord> templates)
    {
        var result = new Dictionary<string, Dictionary<string, string>>(StringComparer.Ordinal);
        foreach (var slot in config.Slots)
            foreach (var language in slot.Value)
            {
                string? text = language.Value switch
                {
                    DisclosureSlotValue.CustomText custom => custom.Text,
                    DisclosureSlotValue.TemplateRef reference when templates.TryGetValue(reference.Ref, out var template) && template.Texts.TryGetValue(language.Key, out var value) => value,
                    _ => null,
                };
                if (text is null) continue;
                if (!result.TryGetValue(language.Key, out var slots)) result.Add(language.Key, slots = new Dictionary<string, string>(StringComparer.Ordinal));
                slots.Add(slot.Key, text);
            }
        return result;
    }

    private static string Slot(IReadOnlyDictionary<string, string> slots, string key) => slots.TryGetValue(key, out var value) ? value : string.Empty;
    private static J.StringValue Text(string value) => new(value);
    private static J.ObjectValue Object(params (string Name, J Value)[] properties) => new(properties.Select(pair => new KeyValuePair<string, J>(pair.Name, pair.Value)));

    private static J.ObjectValue? SetObjectAtPath(J.ObjectValue root, string[] segments, int index, string value)
    {
        var segment = segments[index];
        var next = root.Properties.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
        next.TryGetValue(segment, out var current);
        if (segment.Length == 0) return null;
        var updated = index == segments.Length - 1 ? Text(value) : SetAtPath(current, segments, index + 1, value);
        if (updated is null) return null;
        next[segment] = updated;
        return new J.ObjectValue(next);
    }

    private static J? SetAtPath(J? root, string[] segments, int index, string value)
    {
        if (root is J.ArrayValue array)
        {
            var segment = segments[index];
            if (!int.TryParse(segment, NumberStyles.None, CultureInfo.InvariantCulture, out var position) || position < 0 || position > array.Items.Count || segment != position.ToString(CultureInfo.InvariantCulture))
            {
                return null;
            }
            var items = array.Items.ToList();
            var current = position == items.Count ? null : items[position];
            var updated = index == segments.Length - 1 ? Text(value) : SetAtPath(current, segments, index + 1, value);
            if (updated is null) return null;
            if (position == items.Count) items.Add(updated);
            else items[position] = updated;
            return new J.ArrayValue(items);
        }
        if (root is J.ObjectValue obj) return SetObjectAtPath(obj, segments, index, value);
        // Missing containers beginning at index zero form a new contiguous array.
        if (segments[index] == "0") return SetAtPath(new J.ArrayValue(Array.Empty<J>()), segments, index, value);
        return SetObjectAtPath(new J.ObjectValue(Array.Empty<KeyValuePair<string, J>>()), segments, index, value);
    }

    private static J RestoreRendererObjectShapes(J value) => value switch
    {
        J.ObjectValue obj => new J.ObjectValue(obj.Properties.Select(pair => new KeyValuePair<string, J>(pair.Key,
            pair.Value is J.ArrayValue { Items.Count: 0 } && IsRendererObjectField(pair.Key)
                ? new J.ObjectValue(Array.Empty<KeyValuePair<string, J>>())
                : RestoreRendererObjectShapes(pair.Value)))),
        J.ArrayValue array => new J.ArrayValue(array.Items.Select(RestoreRendererObjectShapes)),
        _ => value,
    };

    private static bool IsRendererObjectField(string key) => key is "content" or "compositionAccessibility" or
        "compositionAppearance" or "compositionBehaviour" or "compositionPlacement";
}
