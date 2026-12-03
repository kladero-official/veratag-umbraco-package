using Kladero.VeraTag.Umbraco.Decoding;
using J = Kladero.VeraTag.Umbraco.Contracts.VeraTagJsonValue;

namespace Kladero.VeraTag.Umbraco.Settings;

public sealed class ConnectionState(VeraTagSettingsRepository store, ProtectedCredentialStore credentials)
{
    public string ReadText(string key) => store.Read(key) is { } value ? WireValues.Text(value) : string.Empty;
    public bool ReadFlag(string key) => store.Read(key) is { } value && WireValues.Bool(value);
    public void SetText(string key, string value) => store.Write(key, new J.StringValue(value));
    public void SetFlag(string key, bool value) => store.Write(key, new J.BooleanValue(value));
    public string ApiKey => ReadText("api-key") is { Length: > 0 } key ? credentials.UnprotectApiKey(key) : string.Empty;
    public void SaveApiKey(string value) => SetText("api-key", value.Length == 0 ? string.Empty : credentials.ProtectApiKey(value));
    public string PushSecret => ReadText("push-secret") is { Length: > 0 } secret ? credentials.UnprotectPushSecret(secret) : string.Empty;
    public void SavePushSecret(string value) => SetText("push-secret", value.Length == 0 ? string.Empty : credentials.ProtectPushSecret(value));
    public J? Read(string key) => store.Read(key);
    public void Save<T>(string key, T value) => store.Write(key, WireValues.Encode(value));
    public void SaveRaw(string key, J value) => store.Write(key, value);
}
