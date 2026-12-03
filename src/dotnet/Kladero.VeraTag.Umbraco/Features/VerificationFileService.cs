using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Microsoft.AspNetCore.Hosting;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class VerificationFileService(IWebHostEnvironment environment, ConnectionState state)
{
    private string Root => Path.Combine(environment.ContentRootPath, "App_Data", "veratag", "verification");
    private static bool Valid(string token) => token.Length is > 0 and <= 200 && token.All(c => char.IsAsciiLetterOrDigit(c) || c is '_' or '-');
    private string PathFor(string token) => Path.Combine(Root, "veratag-verify-" + token + ".txt");
    public VerificationFileState Read(string origin)
    {
        var token = state.ReadText("verification-token");
        var exists = Valid(token) && File.Exists(PathFor(token)) && File.ReadAllText(PathFor(token)) == token;
        return new VerificationFileState(exists, exists ? token : string.Empty, exists ? origin + "/.well-known/veratag-verify-" + token + ".txt" : string.Empty);
    }
    public VerificationFileState Configure(string origin, string token)
    {
        token = token.Trim();
        if (!Valid(token)) throw new VeraTagError(VeraTagErrorCode.VerificationTokenError, 400, "Invalid verification token.", "request", "verificationFileToken");
        var previous = state.ReadText("verification-token");
        if (previous.Length > 0 && previous != token) throw new VeraTagError(VeraTagErrorCode.VerificationConflictError, 409, "Remove the existing verification file first.", "request", "verificationFileToken");
        Directory.CreateDirectory(Root);
        var path = PathFor(token);
        var temporary = path + "." + Guid.NewGuid().ToString("N") + ".tmp";
        try { File.WriteAllText(temporary, token); File.Move(temporary, path, true); }
        finally { if (File.Exists(temporary)) File.Delete(temporary); }
        state.SetText("verification-token", token);
        return Read(origin);
    }
    public VerificationFileState Remove(string origin)
    {
        var token = state.ReadText("verification-token");
        if (Valid(token) && File.Exists(PathFor(token)) && File.ReadAllText(PathFor(token)) == token) File.Delete(PathFor(token));
        state.SetText("verification-token", string.Empty);
        return Read(origin);
    }
    public string? ReadPublic(string token) => Valid(token) && state.ReadText("verification-token") == token && File.Exists(PathFor(token)) && File.ReadAllText(PathFor(token)) == token ? token : null;
}
