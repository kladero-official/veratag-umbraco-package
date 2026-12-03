using System.Globalization;
using System.Text;
using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Decoding;

namespace Kladero.VeraTag.Umbraco.Errors;

public sealed class BackendErrorDescriber
{
    public VeraTagError Describe(BackendResponse response, string operation)
    {
        if (response.IsSuccessful) throw new ArgumentException("Cannot describe a successful response as an error.", nameof(response));
        var status = ((int)response.StatusCode).ToString(CultureInfo.InvariantCulture);
        var reason = PlainText(response.StatusText, 100);
        var detail = PlainText(VeraTagJsonDecoders.DescribeBackendFailureBody(response.Bytes.Span), 300);
        var label = reason.Length == 0 ? status : status + " " + reason;
        var message = detail.Length == 0 ? "Request failed with no further details." : detail;
        return new VeraTagError(VeraTagErrorCode.BackendProtocolError, 502, $"({label}) - {message}", "protocol", operation);
    }

    private static string PlainText(string input, int limit)
    {
        var result = new StringBuilder();
        var inTag = false;
        foreach (var character in input)
        {
            if (character == '<') { inTag = true; continue; }
            if (inTag) { if (character == '>') inTag = false; continue; }
            if (char.IsControl(character) || char.IsWhiteSpace(character))
            {
                if (result.Length > 0 && result[^1] != ' ') result.Append(' ');
            }
            else result.Append(character);
            if (result.Length >= limit) break;
        }
        return result.ToString().Trim();
    }
}
