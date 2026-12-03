using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Storage;
using Kladero.VeraTag.Umbraco.Settings;
namespace Kladero.VeraTag.Umbraco.Features;

public sealed class ConnectionResetService(PushApiConfigurationService push, VerificationFileService verification, RenderScriptCache renderers, VeraTagRepositories snapshots, ConnectionState state)
{
    public async Task<UnregisterResult> UnregisterAsync(string origin, CancellationToken cancellationToken)
    {
        string? warning = null;
        if (state.ApiKey.Length > 0)
        {
            try { await push.RemoveAsync(origin + "/veratag/v1/push-api/receive", cancellationToken).ConfigureAwait(false); }
            catch (VeraTagError error) { warning = error.SafeMessage; }
        }
        ResetLocal(origin);
        return new UnregisterResult(true, warning);
    }
    public void ResetLocal(string origin)
    {
        verification.Remove(origin);
        renderers.Reset();
        snapshots.Reset();
    }
}
