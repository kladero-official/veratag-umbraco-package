using System.Collections.ObjectModel;

namespace Kladero.VeraTag.Umbraco.Contracts;

public abstract record VeraTagJsonValue
{
    private VeraTagJsonValue() { }
    public sealed record ObjectValue : VeraTagJsonValue
    {
        public ObjectValue(IEnumerable<KeyValuePair<string, VeraTagJsonValue>> properties)
        {
            Properties = new ReadOnlyDictionary<string, VeraTagJsonValue>(properties.ToDictionary(StringComparer.Ordinal));
        }
        public IReadOnlyDictionary<string, VeraTagJsonValue> Properties { get; }
    }
    public sealed record ArrayValue : VeraTagJsonValue
    {
        public ArrayValue(IEnumerable<VeraTagJsonValue> items) => Items = Array.AsReadOnly(items.ToArray());
        public IReadOnlyList<VeraTagJsonValue> Items { get; }
    }
    public sealed record StringValue(string Value) : VeraTagJsonValue;
    public sealed record NumberValue(string Lexeme) : VeraTagJsonValue;
    public sealed record BooleanValue(bool Value) : VeraTagJsonValue;
    public sealed record NullValue : VeraTagJsonValue;
}
