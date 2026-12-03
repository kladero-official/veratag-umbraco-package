using Microsoft.AspNetCore.DataProtection;
using Kladero.VeraTag.Umbraco.Errors;
using System.Security.Cryptography;

namespace Kladero.VeraTag.Umbraco.Settings;

public sealed class ProtectedCredentialStore(IDataProtectionProvider provider)
{
    private readonly IDataProtector apiKey = provider.CreateProtector("Kladero.VeraTag.Umbraco.ApiKey.v1");
    private readonly IDataProtector pushSecret = provider.CreateProtector("Kladero.VeraTag.Umbraco.PushSecret.v1");

    public string ProtectApiKey(string value) => apiKey.Protect(value);
    public string ProtectPushSecret(string value) => pushSecret.Protect(value);
    public string UnprotectApiKey(string value) => Unprotect(apiKey, value, "apiKey");
    public string UnprotectPushSecret(string value) => Unprotect(pushSecret, value, "pushSecret");

    private static string Unprotect(IDataProtector protector, string value, string path)
    {
        try { return protector.Unprotect(value); }
        catch (CryptographicException) { throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Stored credential cannot be decrypted with the current key ring.", "persistence", path); }
    }
}
