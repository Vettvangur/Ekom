#if UMBRACO_19
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging;
using System.Globalization;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Infrastructure.BackgroundJobs;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.Umb.Services;

// Umbraco runs this job only on Single / SchedulingPublisher, after the runtime is ready.
// Change the revision only when previously extracted catalog fields become stale.
internal sealed class CatalogIndexUpgrade(
    IConfiguration config, ICoreScopeProvider scopes, IKeyValueService state, IContentService content,
    IIndexDocumentService documents, IIndexerResolver indexers, IDistributedContentIndexRebuilder rebuilder,
    ILogger<CatalogIndexUpgrade> logger) : RecurringBackgroundJobBase(TimeSpan.FromMinutes(5))
{
    private static readonly string[] Aliases = [IndexAliases.DraftContent, IndexAliases.PublishedContent];
    private const string Pending = "pending";
    internal const string Complete = "complete";

    internal static string Key(string alias) => "Ekom.CatalogSearch.v2." + alias;

    public override async Task RunJobAsync(CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        if (!config.GetValue("Ekom:AutoRebuildCatalogIndexes", true) || IsComplete())
        {
            Period = Timeout.InfiniteTimeSpan;
            return;
        }

        // Don't invalidate cached documents during another rebuild or on a site without these indexes.
        foreach (var alias in Aliases)
        {
            var indexer = indexers.GetIndexer(alias);
            if (indexer == null)
            {
                logger.LogWarning("Ekom catalog search upgrade deferred. No indexer registered for {Alias}", alias);
                return;
            }

            var metadata = await indexer.GetMetadataAsync(alias, cancellationToken).ConfigureAwait(false);
            if (metadata.HealthStatus == HealthStatus.Rebuilding) return;
        }

        if (state.GetValue(Key(IndexAliases.DraftContent)) == null)
            await PrepareAsync(cancellationToken).ConfigureAwait(false);

        foreach (var alias in Aliases)
        {
            cancellationToken.ThrowIfCancellationRequested();
            RequestRebuild(alias);
        }

        if (IsComplete()) Period = Timeout.InfiniteTimeSpan;
    }

    private bool IsComplete() => Aliases.All(alias => state.GetValue(Key(alias)) == Complete);

    private async Task PrepareAsync(CancellationToken cancellationToken)
    {
        // The clear and both markers commit together. Never hold the database lock during a rebuild.
        using var scope = scopes.CreateCoreScope();
        scope.WriteLock(Constants.Locks.KeyValues);
        if (state.GetValue(Key(IndexAliases.DraftContent)) == null)
        {
            var existing = content.Count("ekmProduct") > 0 || content.Count("ekmCategory") > 0;
            if (existing)
            {
                logger.LogInformation("Clearing Umbraco's persisted index documents for the Ekom catalog search upgrade");
                await documents.DeleteAllAsync(cancellationToken).ConfigureAwait(false);
            }

            foreach (var alias in Aliases) state.SetValue(Key(alias), existing ? Pending : Complete);
        }
        scope.Complete();
    }

    private void RequestRebuild(string alias)
    {
        var key = Key(alias);
        var previous = state.GetValue(key);
        if (previous is null or Complete) return;

        // A queued rebuild can be lost on shutdown. Retry expired requests without clearing again.
        var now = DateTimeOffset.UtcNow;
        if (long.TryParse(previous, CultureInfo.InvariantCulture, out var requested) &&
            requested > now.AddHours(-1).ToUnixTimeSeconds()) return;

        var stamp = now.ToUnixTimeSeconds().ToString(CultureInfo.InvariantCulture);
        if (!state.TrySetValue(key, previous, stamp)) return;

        if (rebuilder.Rebuild(alias))
        {
            logger.LogInformation("Requested distributed rebuild of {Alias} for Ekom catalog search", alias);
            return;
        }

        state.TrySetValue(key, stamp, Pending);
        logger.LogWarning("Umbraco declined the Ekom rebuild request for {Alias}. Will retry", alias);
    }
}

// A successful Rebuild() only means Umbraco accepted the request. Wait for the publisher's
// completion notification before retiring that index's upgrade, even after an application restart.
internal sealed class CatalogIndexUpgradeCompleted(
    IServerRoleAccessor roles, IKeyValueService state, ILogger<CatalogIndexUpgradeCompleted> logger)
    : INotificationAsyncHandler<IndexRebuildCompletedNotification>
{
    public Task HandleAsync(IndexRebuildCompletedNotification notification, CancellationToken cancellationToken)
    {
        var alias = notification.IndexAlias;
        if (cancellationToken.IsCancellationRequested ||
            roles.CurrentServerRole is not (ServerRole.Single or ServerRole.SchedulingPublisher) ||
            alias is not (IndexAliases.DraftContent or IndexAliases.PublishedContent)) return Task.CompletedTask;

        var key = CatalogIndexUpgrade.Key(alias);
        var stamp = state.GetValue(key);
        if (long.TryParse(stamp, CultureInfo.InvariantCulture, out _) &&
            state.TrySetValue(key, stamp, CatalogIndexUpgrade.Complete))
            logger.LogInformation("Completed Ekom catalog search upgrade for {Alias}", alias);

        return Task.CompletedTask;
    }
}
#endif
