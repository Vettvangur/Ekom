using Ekom.Models;
using Ekom.Umb.Services;
using Umbraco.Cms.Core.Notifications;
using Xunit;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.U19.Tests;

public sealed class CatalogProductMatchCacheTests
{
    private static SearchRequest Request() => new()
    {
        SearchQuery = "shoe", NodeTypeAlias = ["ekmProduct", "ekmVariant"], PageSize = 24,
    };

    [Fact]
    public async Task PagesShareIdsOnlyWithinTheSameSearchScopeUntilPublishedIndexChanges()
    {
        using var cache = new CatalogProductMatchCache();
        var invalidator = new CatalogProductMatchInvalidator(cache);
        var request = Request();
        var reads = 0;
        Task<IReadOnlyList<int>?> Load() =>
            Task.FromResult<IReadOnlyList<int>?>(Enumerable.Range(++reads, 250).ToArray());

        async Task<int> First(string culture = "is-IS") =>
            (await cache.GetAsync(request, culture, Load, default))![0];

        Assert.Equal(1, await First());
        request.Page = 48;
        request.PageSize = 12;
        Assert.Equal(1, await First());
        Assert.Equal(2, await First("en-US"));
        request.StoreAlias = "second";
        Assert.Equal(3, await First());
        request.SearchNodeById = "42";
        Assert.Equal(4, await First());
        request.NodeTypeAlias = ["ekmProduct"];
        Assert.Equal(5, await First());
        request.SearchQuery = "sock";
        Assert.Equal(6, await First());
        invalidator.Handle(new IndexRebuildCompletedNotification(IndexAliases.DraftContent));
        Assert.Equal(6, await First());
        invalidator.Handle(new IndexRebuildCompletedNotification(IndexAliases.PublishedContent));
        Assert.Equal(7, await First());
    }

    [Fact]
    public async Task FrequentInvalidationReleasesCapacityForTheNextPage()
    {
        using var cache = new CatalogProductMatchCache();
        var ids = Enumerable.Range(1, 250_000).ToArray();
        var reads = 0;
        Task<IReadOnlyList<int>?> Load()
        {
            reads++;
            return Task.FromResult<IReadOnlyList<int>?>(ids);
        }
        for (var i = 0; i < 5; i++)
        {
            cache.Invalidate();
            await cache.GetAsync(Request(), null, Load, default);
            await cache.GetAsync(Request(), null, Load, default);
        }
        Assert.Equal(5, reads);
    }

    [Fact]
    public async Task FailuresAndSmallResultsAreNeverReused()
    {
        using var cache = new CatalogProductMatchCache();
        var request = Request();
        foreach (var ids in new IReadOnlyList<int>?[] { null, [], [42], null })
        {
            var result = await cache.GetAsync(request, null, () => Task.FromResult(ids), default);
            Assert.Same(ids, result);
        }
    }

    [Fact]
    public async Task SimultaneousPagesShareOneScanAndCanCancelIndependently()
    {
        using var cache = new CatalogProductMatchCache();
        using var cancellation = new CancellationTokenSource();
        var ready = new TaskCompletionSource<IReadOnlyList<int>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var reads = 0;
        Task<IReadOnlyList<int>?> Load()
        {
            reads++;
            return ready.Task;
        }

        var first = cache.GetAsync(Request(), null, Load, default);
        var second = cache.GetAsync(Request(), null, Load, default);
        var cancelled = cache.GetAsync(Request(), null, Load, cancellation.Token);
        cancellation.Cancel();
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => cancelled);
        ready.SetResult(Enumerable.Range(1, 250).ToArray());
        Assert.Equal(await first, await second);
        Assert.Equal(1, reads);
    }

    [Fact]
    public async Task InvalidationDuringAScanPreventsReusingItsResults()
    {
        using var cache = new CatalogProductMatchCache();
        var ready = new TaskCompletionSource<IReadOnlyList<int>?>(TaskCreationOptions.RunContinuationsAsynchronously);
        var first = cache.GetAsync(Request(), null, () => ready.Task, default);
        cache.Invalidate();
        ready.SetResult(Enumerable.Range(1, 250).ToArray());
        await first;
        var next = await cache.GetAsync(Request(), null, () => Task.FromResult<IReadOnlyList<int>?>([42]), default);
        Assert.Equal(42, Assert.Single(next!));
    }
}
