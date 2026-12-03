using Kladero.VeraTag.Umbraco.Api;
using Kladero.VeraTag.Umbraco.Backend;
using Kladero.VeraTag.Umbraco.Errors;
using Kladero.VeraTag.Umbraco.Features;
using Kladero.VeraTag.Umbraco.Settings;
using Kladero.VeraTag.Umbraco.Storage;
using Microsoft.AspNetCore.Builder;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Infrastructure.DependencyInjection;
using Umbraco.Cms.Web.Common.ApplicationBuilder;
using Umbraco.Extensions;

namespace Kladero.VeraTag.Umbraco.Bootstrap;

public sealed class VeraTagComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        var services = builder.Services;
        services.AddDataProtection(); // Use the host's configured persistent key ring.
        services.AddSingleton<MutationGate>();
        services.AddSingleton<VeraTagHttpClient>();
        services.AddSingleton<VeraTagEndpoints>();
        services.AddSingleton<BackendErrorDescriber>();
        services.AddScoped<ProtectedCredentialStore>();
        services.AddScoped<VeraTagSettingsRepository>();
        services.AddScoped<ConnectionState>();
        services.AddScoped<VeraTagRepositories>();
        services.AddScoped<BackendGateway>();
        services.AddScoped<PushInstructionStore>();
        services.AddScoped<DisclosurePageResolver>();
        services.AddScoped<LanguageResolutionService>();
        services.AddScoped<DisclosurePayloadResolver>();
        services.AddScoped<RenderScriptCache>();
        services.AddScoped<PullSynchronizationService>();
        services.AddScoped<PushApiConfigurationService>();
        services.AddScoped<VerificationFileService>();
        services.AddScoped<ConnectionResetService>();
        services.AddScoped<PushReceiveService>();
        services.AddScoped<ContentOverviewService>();
        services.AddScoped<HostSetupService>();
        services.AddScoped<BackofficeBootstrapService>();
        services.AddScoped<FrontendHtmlInjector>();
        services.AddScoped<AdminAuthorization>();
        services.AddScoped<VeraTagPushController>();
        services.AddScoped<VeraTagVerificationController>();
        services.AddScoped<VeraTagRendererController>();
        services.AddRecurringBackgroundJob<PullRecurringJob>();
        services.AddRecurringBackgroundJob<RenderScriptRecurringJob>();
        services.Configure<UmbracoPipelineOptions>(options => options.AddFilter(new UmbracoPipelineFilter("VeraTag", prePipeline: app => app.UseMiddleware<VeraTagPublicMiddleware>(), postPipeline: app => app.UseMiddleware<VeraTagFrontendMiddleware>())));
    }
}
