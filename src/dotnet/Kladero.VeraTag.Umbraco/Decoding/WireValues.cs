using System.Text.Json;
using Kladero.VeraTag.Umbraco.Errors;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Decoding;

public static class WireValues
{
    public static readonly JsonSerializerOptions Options = new(JsonSerializerDefaults.Web);
    public static J Encode<T>(T value) => VeraTagJsonCodec.Decode(JsonSerializer.SerializeToUtf8Bytes(value, Options));
    public static JsonElement Json(J value) => JsonSerializer.Deserialize<JsonElement>(VeraTagJsonCodec.Encode(value));
    public static J.ObjectValue Object(J value) => value as J.ObjectValue ?? throw Invalid("Expected an object.");
    public static Dictionary<string, J> Copy(J value) => Object(value).Properties.ToDictionary(pair => pair.Key, pair => pair.Value, StringComparer.Ordinal);
    public static J.ArrayValue Array(J value) => value as J.ArrayValue ?? throw Invalid("Expected an array.");
    public static string Text(J value) => value is J.StringValue text ? text.Value : throw Invalid("Expected a string.");
    public static string RequiredText(IReadOnlyDictionary<string, J> value, string key) => value.TryGetValue(key, out var item) && item is J.StringValue text && !string.IsNullOrWhiteSpace(text.Value) ? text.Value.Trim() : throw Invalid("Missing or invalid " + key + ".");
    public static bool Bool(J value) => value is J.BooleanValue boolean ? boolean.Value : throw Invalid("Expected a boolean.");
    public static J.ObjectValue Replace(J value, string key, J item)
    {
        var result = Copy(value);
        result[key] = item;
        return new J.ObjectValue(result);
    }
    public static VeraTagError Invalid(string message) => new(VeraTagErrorCode.InvalidAdminRequestError, 400, message, "request", "$");
}
