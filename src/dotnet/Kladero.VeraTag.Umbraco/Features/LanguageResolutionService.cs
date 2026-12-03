using System.Globalization;
using Kladero.VeraTag.Umbraco.Contracts;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class LanguageResolutionService
{
    public IReadOnlyList<string> ResolveLanguageCandidates(string? acceptLanguage, string? currentPublishedCulture, VisitorMode mode)
    {
        var result = new List<string>();
        if (mode == VisitorMode.VisitorPreferred && acceptLanguage is not null)
        {
            var ranked = new List<(string Tag, decimal Quality, int Order)>();
            var order = 0;
            foreach (var item in acceptLanguage.Split(','))
            {
                var pieces = item.Split(';', StringSplitOptions.TrimEntries);
                var quality = 1m;
                if (pieces.Length > 2 || (pieces.Length == 2 && (!pieces[1].StartsWith("q=", StringComparison.OrdinalIgnoreCase) || !decimal.TryParse(pieces[1].AsSpan(2), NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out quality)))) continue;
                if (quality is > 0 and <= 1) ranked.Add((pieces[0], quality, order));
                order++;
            }
            foreach (var candidate in ranked.OrderByDescending(x => x.Quality).ThenBy(x => x.Order)) Add(candidate.Tag.Replace('-', '_'), result);
        }
        if (mode == VisitorMode.ServerPreferred && currentPublishedCulture is not null) Add(currentPublishedCulture, result);
        return result.AsReadOnly();
    }

    public string? SelectUsableLanguage(IReadOnlyDictionary<string, ResolvedDisclosureTexts> byLanguage, IReadOnlyList<string> candidates, string fallbackLanguage)
    {
        var fallback = Match(byLanguage, fallbackLanguage);
        if (fallback is null) return null;
        foreach (var candidate in candidates)
        {
            var match = Match(byLanguage, candidate);
            if (match is not null) return match;
        }
        return fallback;
    }

    private static string? Match(IReadOnlyDictionary<string, ResolvedDisclosureTexts> available, string requested)
    {
        var trimmed = requested.Trim();
        if (trimmed.Length == 0) return null;
        var exact = MatchExact(available, trimmed);
        if (exact is not null) return exact;
        var baseLanguage = BaseLanguage(trimmed);
        if (baseLanguage.Length == trimmed.Length) return null;
        var neutral = MatchExact(available, baseLanguage);
        if (neutral is not null) return neutral;
        foreach (var pair in available.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (string.Equals(LookupKey(BaseLanguage(pair.Key)), LookupKey(baseLanguage), StringComparison.Ordinal) && pair.Value.IsUsable) return pair.Key;
        }
        return null;
    }

    private static string? MatchExact(IReadOnlyDictionary<string, ResolvedDisclosureTexts> available, string requested)
    {
        if (available.TryGetValue(requested, out var exact) && exact.IsUsable) return requested;
        var key = LookupKey(requested);
        foreach (var pair in available.OrderBy(pair => pair.Key, StringComparer.Ordinal))
        {
            if (string.Equals(LookupKey(pair.Key), key, StringComparison.Ordinal) && pair.Value.IsUsable) return pair.Key;
        }
        return null;
    }

    private static string LookupKey(string tag) => tag.Trim().Replace('-', '_').ToLowerInvariant();

    private static string BaseLanguage(string tag)
    {
        var separator = tag.IndexOf('_', StringComparison.Ordinal);
        if (separator < 0) separator = tag.IndexOf('-', StringComparison.Ordinal);
        return separator < 0 ? tag : tag[..separator];
    }

    private static void Add(string tag, List<string> result)
    {
        var normalized = tag.Trim();
        if (normalized.Length == 0 || normalized.Replace('_', '-').Split('-').Any(part => part.Length == 0 || !part.All(char.IsAsciiLetterOrDigit))) return;
        if (!result.Contains(normalized, StringComparer.Ordinal)) result.Add(normalized);
    }
}
