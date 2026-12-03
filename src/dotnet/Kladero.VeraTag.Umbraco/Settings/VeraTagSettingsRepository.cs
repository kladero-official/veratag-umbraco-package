using System.Data;
using System.Text;
using Kladero.VeraTag.Umbraco.Contracts;
using Kladero.VeraTag.Umbraco.Decoding;
using Kladero.VeraTag.Umbraco.Errors;
using Umbraco.Cms.Infrastructure.Scoping;

namespace Kladero.VeraTag.Umbraco.Settings;

public sealed class VeraTagSettingsRepository(IScopeProvider scopes)
{
    public VeraTagJsonValue? Read(string key)
    {
        using var scope = scopes.CreateScope();
        var values = scope.Database.Fetch<string>("SELECT encrypted_value_or_validated_json FROM veratag_settings WHERE setting_key=@0", key);
        if (values.Count > 1) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Duplicate stored setting.", "persistence", key);
        var result = values.Count == 0 ? null : VeraTagJsonCodec.Decode(Encoding.UTF8.GetBytes(values[0]));
        if (!scope.Complete()) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Could not complete settings read.", "persistence", key);
        return result;
    }

    public void Write(string key, VeraTagJsonValue value)
    {
        using var scope = scopes.CreateScope(IsolationLevel.Serializable);
        var json = Encoding.UTF8.GetString(VeraTagJsonCodec.Encode(value));
        var updated = DateTime.UtcNow;
        var affected = scope.Database.Execute("UPDATE veratag_settings SET encrypted_value_or_validated_json=@0,updated_at=@1 WHERE setting_key=@2", json, updated, key);
        if (affected == 0) scope.Database.Execute("INSERT INTO veratag_settings (setting_key,encrypted_value_or_validated_json,updated_at) VALUES (@0,@1,@2)", key, json, updated);
        else if (affected != 1) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Duplicate stored setting.", "persistence", key);
        if (!scope.Complete()) throw new VeraTagError(VeraTagErrorCode.PersistenceError, 500, "Could not complete settings write.", "persistence", key);
    }
}
