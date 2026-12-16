using Ekom.Umb.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Scoping;
using Umbraco.Cms.Core.Search;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Xunit;
using static Umbraco.Cms.Core.Constants.Search;

namespace Ekom.U19.Tests;

public sealed class CatalogIndexUpgradeTests
{
    private readonly Dictionary<string, string> _markers = new();
    private readonly Mock<IKeyValueService> _state = new();
    private readonly Mock<ICoreScopeProvider> _scopes = new();
    private readonly Mock<IContentService> _content = new();
    private readonly Mock<IIndexDocumentService> _documents = new();
    private readonly Mock<IIndexerResolver> _indexers = new();
    private readonly Mock<IDistributedContentIndexRebuilder> _rebuilder = new();
    private readonly IConfiguration _config = new ConfigurationBuilder().AddInMemoryCollection().Build();
    private readonly List<string> _requests = [];

    public CatalogIndexUpgradeTests()
    {
        _scopes.Setup(x => x.CreateCoreScope()).Returns(Mock.Of<ICoreScope>());
        _content.Setup(x => x.Count("ekmProduct")).Returns(1);
        _state.Setup(x => x.GetValue(It.IsAny<string>())).Returns((string key) => _markers.GetValueOrDefault(key));
        _state.Setup(x => x.SetValue(It.IsAny<string>(), It.IsAny<string>()))
            .Callback((string key, string value) => _markers[key] = value);
        _state.Setup(x => x.TrySetValue(It.IsAny<string>(), It.IsAny<string>(), It.IsAny<string>()))
            .Returns((string key, string previous, string value) =>
            {
                if (_markers.GetValueOrDefault(key) != previous) return false;
                _markers[key] = value;
                return true;
            });
        var indexer = new Mock<IIndexer>();
        indexer.Setup(x => x.GetMetadataAsync(It.IsAny<string>(), It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IndexMetadata(10, HealthStatus.Healthy, "test"));
        _indexers.Setup(x => x.GetIndexer(It.IsAny<string>())).Returns(indexer.Object);
        _rebuilder.Setup(x => x.Rebuild(It.IsAny<string>())).Returns((string alias) =>
        {
            _requests.Add(alias);
            return true;
        });
    }

    private CatalogIndexUpgrade Job() => new(_config, _scopes.Object, _state.Object, _content.Object,
        _documents.Object, _indexers.Object, _rebuilder.Object, NullLogger<CatalogIndexUpgrade>.Instance);

    private Task FinishAsync(string alias, ServerRole role = ServerRole.Single, CancellationToken token = default) =>
        new CatalogIndexUpgradeCompleted(Mock.Of<IServerRoleAccessor>(x => x.CurrentServerRole == role),
            _state.Object, NullLogger<CatalogIndexUpgradeCompleted>.Instance)
            .HandleAsync(new IndexRebuildCompletedNotification(alias), token);

    [Fact]
    public async Task ClearsOnceAndRetiresOnlyAfterBothPublisherCompletions()
    {
        using var job = Job();
        Assert.Equal([ServerRole.Single, ServerRole.SchedulingPublisher], job.ServerRoles);
        await job.RunJobAsync(default);
        Assert.Equal([IndexAliases.DraftContent, IndexAliases.PublishedContent], _requests);
        Assert.NotEqual(Timeout.InfiniteTimeSpan, job.Period);
        await FinishAsync(IndexAliases.DraftContent, ServerRole.Subscriber);
        await FinishAsync(IndexAliases.PublishedContent, token: new CancellationToken(true));
        Assert.DoesNotContain(CatalogIndexUpgrade.Complete, _markers.Values);
        await FinishAsync(IndexAliases.PublishedContent, ServerRole.SchedulingPublisher);
        await job.RunJobAsync(default);
        Assert.NotEqual(Timeout.InfiniteTimeSpan, job.Period);
        await FinishAsync(IndexAliases.DraftContent);
        using var restart = Job();
        await restart.RunJobAsync(default);
        Assert.Equal(Timeout.InfiniteTimeSpan, restart.Period);
        Assert.Equal(2, _requests.Count);
        _documents.Verify(x => x.DeleteAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task InterruptedUpgradeOnlyRetriesTheUnfinishedIndex()
    {
        using var job = Job();
        await job.RunJobAsync(default);
        await FinishAsync(IndexAliases.PublishedContent);
        _markers[CatalogIndexUpgrade.Key(IndexAliases.DraftContent)] = "1";
        using var restart = Job();
        await restart.RunJobAsync(default);
        Assert.Equal([IndexAliases.DraftContent, IndexAliases.PublishedContent, IndexAliases.DraftContent], _requests);
        _documents.Verify(x => x.DeleteAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task FailedClearDoesNotRecordSuccessOrQueueRebuilds()
    {
        _documents.Setup(x => x.DeleteAllAsync(It.IsAny<CancellationToken>())).ThrowsAsync(new InvalidOperationException());
        using var job = Job();
        await Assert.ThrowsAsync<InvalidOperationException>(() => job.RunJobAsync(default));
        Assert.Empty(_markers);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task DeclinedRebuildCanRetryImmediatelyWithoutRepeatingTheClear()
    {
        _rebuilder.SetupSequence(x => x.Rebuild(IndexAliases.DraftContent)).Returns(false).Returns(true);
        using var job = Job();
        await job.RunJobAsync(default);
        await FinishAsync(IndexAliases.DraftContent);
        Assert.NotEqual(CatalogIndexUpgrade.Complete, _markers[CatalogIndexUpgrade.Key(IndexAliases.DraftContent)]);
        await job.RunJobAsync(default);
        _rebuilder.Verify(x => x.Rebuild(IndexAliases.DraftContent), Times.Exactly(2));
        _rebuilder.Verify(x => x.Rebuild(IndexAliases.PublishedContent), Times.Once);
        _documents.Verify(x => x.DeleteAllAsync(It.IsAny<CancellationToken>()), Times.Once);
    }

    [Fact]
    public async Task EmptyCatalogRequiresNoClearOrRebuild()
    {
        _content.Setup(x => x.Count("ekmProduct")).Returns(0);
        using var job = Job();
        await job.RunJobAsync(default);
        Assert.Equal(Timeout.InfiniteTimeSpan, job.Period);
        Assert.Empty(_documents.Invocations);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task OptOutDoesNotChangeState()
    {
        _config["Ekom:AutoRebuildCatalogIndexes"] = "false";
        using var job = Job();
        await job.RunJobAsync(default);
        Assert.Empty(_state.Invocations);
        Assert.Empty(_documents.Invocations);
        Assert.Empty(_requests);
    }

    [Fact]
    public async Task WaitsForAnExistingRebuildBeforeClearing()
    {
        var busy = new Mock<IIndexer>();
        busy.Setup(x => x.GetMetadataAsync(IndexAliases.PublishedContent, It.IsAny<CancellationToken>()))
            .ReturnsAsync(new IndexMetadata(1, HealthStatus.Rebuilding, "test"));
        _indexers.Setup(x => x.GetIndexer(IndexAliases.PublishedContent)).Returns(busy.Object);
        using var job = Job();
        await job.RunJobAsync(default);
        Assert.Empty(_markers);
        Assert.Empty(_documents.Invocations);
        Assert.Empty(_requests);
    }
}
