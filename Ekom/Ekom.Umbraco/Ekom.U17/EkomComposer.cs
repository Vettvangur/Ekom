using Ekom.Umb.Cache;
using Microsoft.Extensions.DependencyInjection;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.DependencyInjection;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Routing;
using Umbraco.Cms.Infrastructure.HybridCache;

namespace Ekom.Umb;

/// <summary>
/// Hooks Ekom into the Umbraco 17 application startup lifecycle.
/// </summary>
public sealed class EkomComposer : IComposer
{
    public void Compose(IUmbracoBuilder builder)
    {
        builder.ContentFinders()
            .InsertBefore<ContentFinderByPageIdQuery, CatalogContentFinder>();
        builder.UrlProviders()
            .Insert<CatalogUrlProvider>();

        builder.Services.AddSingleton<IDocumentSeedKeyProvider, EkomCatalogSeedKeyProvider>();

        // Payment providers read their settings from the Umbraco payment provider nodes.
        builder.Services.AddTransient<Ekom.Payments.IUmbracoService, Ekom.Payments.Umb.UmbracoService>();
        builder.Services.AddSingleton<Ekom.Payments.IPaymentExecutionContext, Ekom.Payments.Umb.UmbracoPaymentExecutionContext>();

        builder.Components()
            .Append<EnsureTablesExist>()
            .Append<EnsureNodesExist>()
            .Append<EkomStartup>()
            .Append<TrackingAutomationEvents>();

        builder
            .AddNotificationAsyncHandler<ContentPublishedNotification, UmbracoEventListeners>()
            .AddNotificationAsyncHandler<ContentUnpublishedNotification, UmbracoEventListeners>()
            .AddNotificationAsyncHandler<ContentSavingNotification, RichTextSavingNotificationHandler>()
            .AddNotificationAsyncHandler<ContentSavingNotification, SlugSavingNotificationHandler>()
            .AddNotificationAsyncHandler<ContentSavingNotification, UmbracoEventListeners>()
            .AddNotificationAsyncHandler<ContentDeletedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<ContentMovedToRecycleBinNotification, UmbracoEventListeners>()
            .AddNotificationHandler<ContentMovedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<DomainSavedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<DomainDeletedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<ServerVariablesParsingNotification, UmbracoEventListeners>()
            .AddNotificationHandler<LanguageSavedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<LanguageDeletedNotification, UmbracoEventListeners>()
            .AddNotificationHandler<UmbracoApplicationStartedNotification, EkomCacheInitializationHandler>();

        builder.Services.AddEkom(builder.Config);
#if UMBRACO_19
        // Defer until all composers (including Umbraco Search) have registered their services.
        builder.WithCollectionBuilder<Services.CatalogSearchRegistration>();
        builder.AddNotificationAsyncHandler<IndexRebuildCompletedNotification, Services.CatalogIndexUpgradeCompleted>();
        builder.AddNotificationHandler<ContentCacheRefresherNotification, Services.CatalogProductMatchInvalidator>();
        builder.AddNotificationHandler<ContentIndexingNotification, Services.CatalogProductMatchInvalidator>();
        builder.AddNotificationHandler<IndexRebuildStartingNotification, Services.CatalogProductMatchInvalidator>();
        builder.AddNotificationHandler<IndexRebuildCompletedNotification, Services.CatalogProductMatchInvalidator>();
#endif
    }
}
