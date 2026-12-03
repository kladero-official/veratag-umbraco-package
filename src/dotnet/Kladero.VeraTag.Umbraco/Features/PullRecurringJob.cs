using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using Kladero.VeraTag.Umbraco.Errors;
using Umbraco.Cms.Infrastructure.BackgroundJobs;

namespace Kladero.VeraTag.Umbraco.Features;

// A short native tick checks the persisted due time, which is reset by manual and scheduled pulls.
public sealed class PullRecurringJob(IServiceScopeFactory scopes, ILogger<PullRecurringJob> logger) : RecurringBackgroundJobBase(TimeSpan.FromMinutes(1))
{
    public override TimeSpan Delay => TimeSpan.FromMinutes(1);
    public override async Task RunJobAsync(CancellationToken cancellationToken)
    {
        using var scope = scopes.CreateScope();
        try
        {
            scope.ServiceProvider.GetRequiredService<Kladero.VeraTag.Umbraco.Settings.ConnectionState>().SetText("last-job-tick", DateTimeOffset.UtcNow.ToString("O"));
            await scope.ServiceProvider.GetRequiredService<PullSynchronizationService>().RunIfDueAsync(cancellationToken).ConfigureAwait(false);
        }
        catch (VeraTagError error) { logger.LogError("vera[tag] scheduled pull failed: {Message}", error.SafeMessage); }
    }
}
