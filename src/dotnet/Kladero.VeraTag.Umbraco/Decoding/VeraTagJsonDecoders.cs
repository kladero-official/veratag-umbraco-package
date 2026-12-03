using System.Buffers;
using System.Collections.ObjectModel;
using System.Globalization;
using System.Text;
using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Errors;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Decoding;

public static class VeraTagJsonDecoders
{
    private static readonly string[] TimestampFormats = ["yyyy-MM-dd'T'HH:mm:sszzz", "yyyy-MM-dd'T'HH:mm:ss.FFFFFFFzzz"];
    // Bound the parse to the default ASP.NET Core Kestrel request-body limit.
    public const int MaximumPayloadBytes = 30_000_000;

    public static VeraTagJsonValue DecodeDocument(ReadOnlySpan<byte> json, VeraTagErrorCode errorCode = VeraTagErrorCode.BackendPayloadError)
    {
        using var document = ReadDocument(json, out var error);
        if (document is null) throw new VeraTagError(errorCode, 400, error, errorCode == VeraTagErrorCode.BackendPayloadError ? "payload" : "request", "$");
        return DecodeNode(document.RootElement, "$", errorCode);
    }

    public static (string Status, string? Message) DecodeCompatibility(ReadOnlySpan<byte> body)
    {
        using var document = ReadDocument(body, out _);
        if (document is null || document.RootElement.ValueKind != JsonValueKind.Object) return ("ok", null);
        var root = document.RootElement;
        if (!root.TryGetProperty("status", out var status) || status.ValueKind != JsonValueKind.String) return ("ok", null);
        var message = root.TryGetProperty("message", out var value) && value.ValueKind == JsonValueKind.String ? value.GetString() : null;
        return status.GetString() switch
        {
            "CMS_PLUGIN_UPDATE_REQUIRED" => ("update_required", message ?? "This package version is no longer supported. Please update."),
            "CMS_PLUGIN_DISABLED" => ("disabled", message ?? "This integration is currently disabled on the vera[tag] platform."),
            _ => ("ok", null)
        };
    }

    public static string DescribeBackendFailureBody(ReadOnlySpan<byte> body)
    {
        if (body.IsEmpty) return string.Empty;
        using var document = ReadDocument(body, out _);
        if (document is not null && document.RootElement.ValueKind == JsonValueKind.Object)
        {
            var messages = document.RootElement.EnumerateObject().Where(property => property.NameEquals("message")).ToArray();
            if (messages.Length == 1 && messages[0].Value.ValueKind == JsonValueKind.String &&
                messages[0].Value.GetString() is string text && !string.IsNullOrWhiteSpace(text))
                return text;
        }
        // The protocol is already unsuccessful; a bounded excerpt explains a non-JSON gateway error.
        return Encoding.UTF8.GetString(body[..Math.Min(body.Length, 4096)]);
    }

    private static JsonDocument? ReadDocument(ReadOnlySpan<byte> json, out string error)
    {
        if (json.Length > MaximumPayloadBytes)
        {
            error = "Payload exceeds the body limit.";
            return null;
        }
        for (var remaining = json; !remaining.IsEmpty;)
        {
            if (Rune.DecodeFromUtf8(remaining, out _, out var consumed) != OperationStatus.Done)
            {
                error = "Malformed UTF-8.";
                return null;
            }
            remaining = remaining[consumed..];
        }
        try
        {
            var document = JsonDocument.Parse(json.ToArray(), new JsonDocumentOptions { MaxDepth = 64 });
            error = string.Empty;
            return document;
        }
        catch (JsonException)
        {
            error = "Malformed JSON.";
            return null;
        }
    }

    public static VeraTagJsonValue DecodeJsonValue(JsonElement element) => DecodeNode(element, "$", VeraTagErrorCode.BackendPayloadError);

    private static VeraTagJsonValue DecodeNode(JsonElement element, string path, VeraTagErrorCode errorCode)
    {
        switch (element.ValueKind)
        {
            case JsonValueKind.Object:
                var properties = new Dictionary<string, J>(StringComparer.Ordinal);
                foreach (var property in element.EnumerateObject())
                {
                    var field = path + "." + property.Name;
                    if (!properties.TryAdd(property.Name, DecodeNode(property.Value, field, errorCode))) throw new VeraTagError(errorCode, 400, "Duplicate property.", errorCode == VeraTagErrorCode.BackendPayloadError ? "payload" : "request", field);
                }
                return new J.ObjectValue(properties);
            case JsonValueKind.Array:
                return new J.ArrayValue(element.EnumerateArray().Select((item, index) => DecodeNode(item, $"{path}[{index}]", errorCode)));
            case JsonValueKind.String: return new J.StringValue(element.GetString() ?? throw Invalid(path, "Expected a string."));
            case JsonValueKind.Number: return new J.NumberValue(element.GetRawText());
            case JsonValueKind.True: return new J.BooleanValue(true);
            case JsonValueKind.False: return new J.BooleanValue(false);
            case JsonValueKind.Null: return new J.NullValue();
            default: throw Invalid(path, "Invalid JSON kind.");
        }
    }

    public static Snapshot DecodeSnapshot(ReadOnlySpan<byte> json)
    {
        var root = Object(DecodeDocument(json), "$");
        var channel = Object(Required(root, "channelDetails"), "channelDetails");
        var paths = Object(Required(channel, "paths"), "channelDetails.paths");
        var details = new ChannelDetails(NullableString(Required(channel, "displayName"), "displayName"),
            new ChannelPaths(PathValue(paths, "channelDashboardPath"), PathValue(paths, "channelDisclosureConfigurationsPath"),
                PathValue(paths, "channelDisclosureTextTemplatesPath"), PathValue(paths, "channelDisclosurePlacementsPath"),
                PathValue(paths, "channelContentManagementPath"), PathValue(paths, "channelSettingsPath")),
            Language(String(Required(channel, "visitorPreferredDisclosureLanguageMode"), "visitorPreferredDisclosureLanguageMode"),
                String(Required(channel, "visitorFallbackDisclosureLanguageBcp47"), "visitorFallbackDisclosureLanguageBcp47")),
            DecodeEmbeddedPushStatus(channel));
        return new Snapshot(details,
            Dictionary(Required(root, "configurations"), "configurations", DecodeConfiguration),
            Dictionary(Required(root, "placements"), "placements", DecodePlacement),
            Dictionary(Required(root, "textTemplates"), "textTemplates", DecodeTemplate),
            Array(Required(root, "pages"), "pages", DecodePage));
    }

    private static EmbeddedPushStatus? DecodeEmbeddedPushStatus(IReadOnlyDictionary<string, J> channel)
    {
        if (!channel.TryGetValue("pushApiStatus", out var status) || status is J.NullValue) return null;
        var item = Object(status, "channelDetails.pushApiStatus");
        var attempt = NullableString(Required(item, "lastPushAttemptStatus"), "lastPushAttemptStatus") switch
        {
            null => (PushAttemptStatus?)null,
            "SUCCESS" => PushAttemptStatus.Success,
            "FAILURE" => PushAttemptStatus.Failure,
            _ => throw Invalid("lastPushAttemptStatus", "Unsupported push status."),
        };
        return new EmbeddedPushStatus(Boolean(item, "configured"), Boolean(item, "enabled"), Boolean(item, "hasSecret"),
            NullableString(Required(item, "secretStub"), "secretStub"), Timestamp(item, "lastPushAttemptAt"), attempt,
            NullableString(Required(item, "lastPushAttemptStatusMessage"), "lastPushAttemptStatusMessage"),
            Timestamp(item, "lastSuccessfulPushAt"), NullableString(Required(item, "lastSuccessfulPushMessage"), "lastSuccessfulPushMessage"));
    }

    private static bool Boolean(IReadOnlyDictionary<string, J> value, string field) => Required(value, field) is J.BooleanValue boolean ? boolean.Value : throw Invalid(field, "Expected boolean.");

    private static DateTimeOffset? Timestamp(IReadOnlyDictionary<string, J> value, string field)
    {
        var text = NullableString(Required(value, field), field);
        if (text is null) return null;
        if (text.EndsWith('Z')) text = text[..^1] + "+00:00";
        if (!DateTimeOffset.TryParseExact(text, TimestampFormats, CultureInfo.InvariantCulture, DateTimeStyles.None, out var parsed))
            throw Invalid(field, "Expected an ISO-8601 timestamp with an explicit UTC offset.");
        return parsed.ToUniversalTime();
    }

    public static ConfigurationRecord DecodeConfiguration(string reference, J value)
    {
        var item = Object(value, reference);
        return new ConfigurationRecord(reference, Text(item, "name"),
            Array(Required(item, "placementRefs"), "placementRefs", v => String(v, "placementRefs[]")),
            Dictionary(Required(item, "slots"), "slots", (_, languages) =>
                Dictionary(languages, "slots.languages", (_, slot) => DecodeSlot(slot))),
            Issues(item));
    }

    public static PlacementRecord DecodePlacement(string reference, J value)
    {
        var item = Object(value, reference);
        var schema = Object(Required(item, "schema"), "schema");
        var renderer = Object(Required(item, "renderScript"), "renderScript");
        var parameters = Required(item, "rawParams");
        Object(parameters, "rawParams");
        var fileName = Text(renderer, "fileName");
        var releaseVersion = Text(renderer, "scriptReleaseVersion");
        if (!RendererRequirement.IsValidFileName(fileName)) throw Invalid("renderScript.fileName", "Invalid renderer filename.");
        if (!RendererRequirement.IsValidVersion(releaseVersion)) throw Invalid("renderScript.scriptReleaseVersion", "Invalid renderer release version.");
        return new PlacementRecord(reference, Text(item, "name"), Text(schema, "schemaName"), Text(schema, "schemaVersion"),
            new RendererRequirement(fileName, releaseVersion), parameters,
            Dictionary(Required(item, "slotBindings"), "slotBindings", (key, slot) => String(slot, key)), Issues(item));
    }

    public static TextTemplateRecord DecodeTemplate(string reference, J value)
    {
        var item = Object(value, reference);
        return new TextTemplateRecord(reference, Text(item, "name"),
            Dictionary(Required(item, "texts"), "texts", (key, text) => String(text, key)), Issues(item));
    }

    public static PageRecord DecodePage(J value)
    {
        var item = Object(value, "pages[]");
        return new PageRecord(Text(item, "pageUrl"), Array(Required(item, "content"), "content", DecodeContent));
    }

    public static ContentRecord DecodeContent(J value)
    {
        var item = Object(value, "content[]");
        return new ContentRecord(Text(item, "contentId"), Text(item, "contentType"), Text(item, "contentHtmlTag"),
            Required(item, "contentDisplay"), NullableString(Required(item, "disclosureType"), "disclosureType"),
            NullableString(Required(item, "configurationRef"), "configurationRef"),
            Required(item, "shouldBeDisclosed") switch { J.NullValue => null, J.BooleanValue b => b.Value, _ => throw Invalid("shouldBeDisclosed", "Expected boolean or null.") }, Issues(item));
    }

    private static DisclosureSlotValue DecodeSlot(J value)
    {
        var item = Object(value, "slot");
        if (item.Count == 1 && item.TryGetValue("templateRef", out var reference)) return new DisclosureSlotValue.TemplateRef(String(reference, "templateRef"));
        if (item.Count == 1 && item.TryGetValue("custom", out var custom)) return new DisclosureSlotValue.CustomText(String(custom, "custom"));
        throw Invalid("slot", "Expected exactly one templateRef or custom property.");
    }

    private static IReadOnlyList<IssueRecord> Issues(IReadOnlyDictionary<string, J> value) => Array(Required(value, "issues"), "issues", issue =>
    {
        var item = Object(issue, "issue");
        long? id = Required(item, "id") switch
        {
            J.NullValue => null,
            J.NumberValue n when long.TryParse(n.Lexeme, NumberStyles.Integer, CultureInfo.InvariantCulture, out var number) => number,
            _ => throw Invalid("issue.id", "Expected integer or null."),
        };
        return new IssueRecord(id, Text(item, "reason"), Text(item, "impact"), Text(item, "message"), Timestamp(item, "detectedAt"));
    });

    public static PushReceiveEnvelope DecodePushEnvelope(ReadOnlySpan<byte> json)
    {
        if (DecodeDocument(json, VeraTagErrorCode.InvalidPushEnvelopeError) is not J.ObjectValue envelope ||
            !envelope.Properties.TryGetValue("instruction", out var instructionNode) || instructionNode is not J.StringValue instructionText ||
            !envelope.Properties.TryGetValue("data", out var dataNode) || dataNode is not J.ObjectValue data)
            throw new VeraTagError(VeraTagErrorCode.InvalidPushEnvelopeError, 400, "Push payload must contain string instruction and object data.", "request", "$");
        var instructionName = instructionText.Value.Trim();
        if (instructionName.Length == 0)
            throw new VeraTagError(VeraTagErrorCode.InvalidPushInstructionError, 400, "Push instruction is required.", "request", "instruction");
        PushInstruction? instruction = instructionName switch
        {
            "WEB_CONTENT_UPSERT" => PushInstruction.WebContentUpsert,
            "WEB_CONTENT_DELETE" => PushInstruction.WebContentDelete,
            "WEB_CONFIGURATION_UPSERT" => PushInstruction.WebConfigurationUpsert,
            "WEB_CONFIGURATION_DELETE" => PushInstruction.WebConfigurationDelete,
            "WEB_PLACEMENT_UPSERT" => PushInstruction.WebPlacementUpsert,
            "WEB_PLACEMENT_DELETE" => PushInstruction.WebPlacementDelete,
            "WEB_TEXT_TEMPLATE_UPSERT" => PushInstruction.WebTextTemplateUpsert,
            "WEB_TEXT_TEMPLATE_DELETE" => PushInstruction.WebTextTemplateDelete,
            "CHANNEL_UPSERT" => PushInstruction.ChannelUpsert,
            "CHANNEL_DELETE" => PushInstruction.ChannelDelete,
            _ => null,
        };
        // Unknown but structurally valid instructions reach the authenticated application boundary
        // so their original name and derived reference can be included in failed push history.
        return new PushReceiveEnvelope(instructionName, instruction, data, DerivePushReference(instruction, data));
    }

    private static string? DerivePushReference(PushInstruction? instruction, J.ObjectValue data)
    {
        foreach (var key in new[] { "configurationRef", "placementRef", "textTemplateRef", "contentId", "channelPublicId" })
        {
            if (data.Properties.TryGetValue(key, out var value) && value is J.StringValue text && !string.IsNullOrWhiteSpace(text.Value))
                return text.Value.Trim();
        }
        if (instruction == PushInstruction.WebContentUpsert && data.Properties.TryGetValue("content", out var content) &&
            content is J.ObjectValue item && item.Properties.TryGetValue("contentId", out var id) && id is J.StringValue contentId)
            return contentId.Value.Trim();
        return null;
    }

    public static ChannelLanguageSettings DecodeLanguageSettings(ReadOnlySpan<byte> json)
    {
        var root = Object(DecodeDocument(json), "$");
        return Language(Text(root, "preferredMode"), Text(root, "fallbackLanguageBcp47"));
    }

    private static ChannelLanguageSettings Language(string mode, string fallback)
    {
        mode = mode.Trim();
        fallback = fallback.Trim().ToLowerInvariant();
        var typedMode = mode switch { "visitor_preferred" => VisitorMode.VisitorPreferred, "server_preferred" => VisitorMode.ServerPreferred, _ => throw Invalid("preferredMode", "Unknown language mode.") };
        if (!Enum.TryParse<SupportedDisclosureLanguage>(fallback, true, out var language) || !Enum.IsDefined(language) || !string.Equals(language.ToString().ToLowerInvariant(), fallback, StringComparison.Ordinal)) throw Invalid("fallbackLanguageBcp47", "Unsupported fallback language.");
        return new ChannelLanguageSettings(typedMode, fallback, true);
    }

    public static UpdateSettingsRequest DecodeSettingsUpdate(ReadOnlySpan<byte> json
    )
    {
        var root = AdminObject(json);
        string? key = null;
        if (root.TryGetValue("apiKey", out var keyValue))
            key = keyValue is J.StringValue apiKey ? apiKey.Value.Trim() : throw InvalidAdmin("apiKey", "Expected string.");
        foreach (var field in root.Keys)
        {
            if (field != "apiKey") throw InvalidAdmin(field, "Unexpected settings field.");
        }
        return new UpdateSettingsRequest(key
        );
    }

    public static HostSetupRequest DecodeHostSetupRequest(ReadOnlySpan<byte> json)
    {
        if (AdminObject(json).Count != 0) throw InvalidAdmin("$", "Expected empty object.");
        return new HostSetupRequest();
    }

    private static IReadOnlyDictionary<string, J> AdminObject(ReadOnlySpan<byte> json) =>
        DecodeDocument(json, VeraTagErrorCode.InvalidAdminRequestError) is J.ObjectValue obj
            ? obj.Properties : throw InvalidAdmin("$", "Expected object.");

    private static VeraTagError InvalidAdmin(string path, string message) => new(VeraTagErrorCode.InvalidAdminRequestError, 400, message, "request", path);

    public static ContentOverviewQuery DecodeContentQuery(IQueryCollection query)
    {
        string? Single(string key) => !query.TryGetValue(key, out var values) ? null : values.Count == 1 ? values[0] : throw InvalidAdmin(key, "Expected one value.");
        IReadOnlyList<string> Multiple(string key) => query.TryGetValue(key, out var values)
            ? System.Array.AsReadOnly(values.Select(value => value ?? throw InvalidAdmin(key, "Null query value.")).Where(value => !string.IsNullOrWhiteSpace(value)).ToArray())
            : System.Array.Empty<string>();
        int Integer(string key, int initial) => Single(key) is not string value ? initial : int.TryParse(value, NumberStyles.Integer, CultureInfo.InvariantCulture, out int result) ? result : throw InvalidAdmin(key, "Expected integer.");
        var sort = Single("sortBy") switch
        {
            null or "ADDED_ORDER" => ContentSortField.AddedOrder,
            "CONTENT_TYPE" => ContentSortField.ContentType,
            "DISCLOSURE_TYPE" => ContentSortField.DisclosureType,
            "PAGE_URL" => ContentSortField.PageUrl,
            _ => throw InvalidAdmin("sortBy", "Unsupported sort field."),
        };
        var direction = Single("sortDir") switch { null or "desc" => SortDirection.Desc, "asc" => SortDirection.Asc, _ => throw InvalidAdmin("sortDir", "Unsupported sort direction.") };
        var disclosed = Single("isDisclosed") switch { null => (bool?)null, "true" => true, "false" => false, _ => throw InvalidAdmin("isDisclosed", "Expected boolean.") };
        var pageSize = Integer("pageSize", 15);
        return new ContentOverviewQuery(Single("searchText") ?? string.Empty, Multiple("contentType[]"), Multiple("disclosureType[]"), Multiple("pageUrl[]"), disclosed, Multiple("issueImpact[]"), sort, direction, Math.Max(1, Integer("pageNumber", 1)), pageSize <= 0 ? 15 : Math.Min(pageSize, 100));
    }

    public static IReadOnlyDictionary<string, J> Object(J value, string path) => value is J.ObjectValue obj ? obj.Properties : throw Invalid(path, "Expected object.");
    public static J Required(IReadOnlyDictionary<string, J> value, string field) => value.TryGetValue(field, out var result) ? result : throw Invalid(field, "Required field missing.");
    public static string Text(IReadOnlyDictionary<string, J> value, string field) => String(Required(value, field), field);
    public static string String(J value, string field) => value is J.StringValue text ? text.Value : throw Invalid(field, "Expected string.");
    public static string? NullableString(J value, string field) => value is J.NullValue ? null : String(value, field);
    private static string PathValue(IReadOnlyDictionary<string, J> value, string field)
    {
        var path = Text(value, field);
        if (!path.StartsWith('/') || path.StartsWith("//", StringComparison.Ordinal) || path.Contains('\\', StringComparison.Ordinal) || path.Any(char.IsControl)) throw Invalid(field, "Expected same-origin relative path.");
        return path;
    }
    private static IReadOnlyList<T> Array<T>(J value, string field, Func<J, T> decode) => value is J.ArrayValue array ? System.Array.AsReadOnly(array.Items.Select(decode).ToArray()) : throw Invalid(field, "Expected array.");
    private static IReadOnlyDictionary<string, T> Dictionary<T>(J value, string field, Func<string, J, T> decode) => new ReadOnlyDictionary<string, T>(Object(value, field).ToDictionary(pair => pair.Key, pair => decode(pair.Key, pair.Value), StringComparer.Ordinal));
    private static VeraTagError Invalid(string path, string message) => new(VeraTagErrorCode.BackendPayloadError, 400, message, "payload", path);
}
