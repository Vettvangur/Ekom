using Ekom.AI.Provisioning;
using Ekom.AI.Services;
using Ekom.AI.Tools;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Umbraco.AI.Extensions;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;

namespace Ekom.AI;

/// <summary>
/// Registers the Ekom order tools for Umbraco AI.
/// </summary>
public static class EkomAIBuilderExtensions
{
    /// <summary>
    /// Enables the read-only Ekom order tools. Settings are read from the <c>Ekom:AI</c>
    /// configuration section and then from <paramref name="configure"/>.
    /// Without this call the tools answer that they are not enabled.
    /// </summary>
    public static IUmbracoBuilder AddEkomAI(this IUmbracoBuilder builder, Action<EkomAIOptions>? configure = null)
    {
        ArgumentNullException.ThrowIfNull(builder);

        var options = builder.Services.AddOptions<EkomAIOptions>().BindConfiguration(EkomAIConstants.ConfigurationSection);

        if (configure != null)
        {
            options.Configure(configure);
        }

        builder.Services.TryAddScoped<IEkomOrdersAuthorization, EkomOrdersAuthorization>();
        builder.Services.TryAddScoped<IEkomOrdersRepository, EkomOrdersRepository>();
        builder.Services.TryAddScoped(provider => new EkomOrdersReadService(
            provider.GetRequiredService<IEkomOrdersAuthorization>(),
            provider.GetRequiredService<IEkomOrdersRepository>(),
            provider.GetRequiredService<Microsoft.Extensions.Options.IOptions<EkomAIOptions>>(),
            provider.GetService<TimeProvider>()));

        // The same settings, read now: which tools exist is decided while the site is composed.
        var startup = new EkomAIOptions();
        builder.Config.GetSection(EkomAIConstants.ConfigurationSection).Bind(startup);
        configure?.Invoke(startup);

        if (!startup.IncludeActivityLog)
        {
            builder.AITools().Exclude<EkomOrderActivityTool>();
        }

        if (startup.ProvisionAgent)
        {
            builder.AddNotificationAsyncHandler<UmbracoApplicationStartedNotification, EkomAIAgentInstaller>();
        }

        return builder;
    }
}
