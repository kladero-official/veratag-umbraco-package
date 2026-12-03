using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Settings;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Kladero.VeraTag.Umbraco.Features;

public sealed class RenderScriptRecurringJob(IServiceScopeFactory scopes, ILogger<RenderScriptRecurringJob> logger) : RecurringBackgroundJobBase(TimeSpan.FromMinutes(45))
{
    public override async Task RunJobAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        var services = scope.ServiceProvider;
        try
        {
            await services.GetRequiredService<MutationGate>().RunAsync(async () =>
            {
                if (services.GetRequiredService<ConnectionState>().ApiKey.Length == 0) return false;
                await services.GetRequiredService<RenderScriptCache>().ReconcileAsync(cancellationToken).ConfigureAwait(false);
                return true;
            }, cancellationToken).ConfigureAwait(false);
        }
        catch (VeraTagError error) { logger.LogError("vera[tag] renderer reconciliation failed: {Message}", error.SafeMessage); }
    }
}
