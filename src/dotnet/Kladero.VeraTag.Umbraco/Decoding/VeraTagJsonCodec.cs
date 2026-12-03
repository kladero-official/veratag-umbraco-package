using System.Buffers;
using System.Text.Encodings.Web;
using System.Text.Json;
using Kladero.VeraTag.Umbraco.Contracts;

namespace Kladero.VeraTag.Umbraco.Decoding;

public static class VeraTagJsonCodec
{
    public static VeraTagJsonValue Decode(ReadOnlySpan<byte> json) => VeraTagJsonDecoders.DecodeDocument(json);

    public static byte[] Encode(VeraTagJsonValue value)
    {
        var buffer = new ArrayBufferWriter<byte>();
        using var writer = new Utf8JsonWriter(buffer, new JsonWriterOptions { Encoder = JavaScriptEncoder.Default, MaxDepth = 64 });
        Write(writer, value);
        writer.Flush();
        return buffer.WrittenSpan.ToArray();
    }

    private static void Write(Utf8JsonWriter writer, VeraTagJsonValue value)
    {
        switch (value)
        {
            case VeraTagJsonValue.ObjectValue obj:
                writer.WriteStartObject();
                foreach (var pair in obj.Properties)
                {
                    writer.WritePropertyName(pair.Key);
                    Write(writer, pair.Value);
                }
                writer.WriteEndObject();
                break;
            case VeraTagJsonValue.ArrayValue array:
                writer.WriteStartArray();
                foreach (var item in array.Items) Write(writer, item);
                writer.WriteEndArray();
                break;
            case VeraTagJsonValue.StringValue text: writer.WriteStringValue(text.Value); break;
            case VeraTagJsonValue.NumberValue number: writer.WriteRawValue(number.Lexeme, skipInputValidation: false); break;
            case VeraTagJsonValue.BooleanValue boolean: writer.WriteBooleanValue(boolean.Value); break;
            case VeraTagJsonValue.NullValue: writer.WriteNullValue(); break;
            default: throw new InvalidOperationException("Unknown JSON value kind.");
        }
    }
}
