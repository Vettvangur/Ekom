using Ekom.Models;
using Ekom.Models.Manager;
using Ekom.Repositories;
using Ekom.Services;
using LinqToDB;
using LinqToDB.Data;
using Microsoft.Data.Sqlite;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using Xunit;

namespace Ekom.Tests.Tests;

public class ManagerRepositoryStoreLookupTests
{
    [Fact]
    public void IdentifierQueryMatchesNumberReferenceOrIdExactlyWithinTheStore()
    {
        var id = Guid.NewGuid();
        var rows = new[]
        {
            new OrderData { StoreAlias = "main", OrderNumber = "11921", ReferenceId = 555, UniqueId = id },
            new OrderData { StoreAlias = "main", OrderNumber = "OTHER", ReferenceId = 11921 },
            new OrderData { StoreAlias = "other", OrderNumber = "11921", ReferenceId = 11921 },
            new OrderData { StoreAlias = "main", OrderNumber = "119210", ReferenceId = 119210 },
        }.AsQueryable();

        Assert.Equal(2, ManagerRepository.OrderIdentifierQuery(rows, "11921", "main").Count());
        Assert.Equal(id, Assert.Single(ManagerRepository.OrderIdentifierQuery(rows, "555", "main")).UniqueId);
        Assert.Equal(id, Assert.Single(ManagerRepository.OrderIdentifierQuery(rows, id.ToString(), "main")).UniqueId);
        Assert.Empty(ManagerRepository.OrderIdentifierQuery(rows, "missing", "main"));
        Assert.Empty(ManagerRepository.OrderIdentifierQuery(rows, id.ToString(), "other"));
    }

    [Fact]
    public async Task FindOrdersByIdentifierIsStoreScopedPagedNewestFirstAndSkipsTheSnapshot()
    {
        using var f = new Database();
        var oldest = f.Add("main", "A-1", new DateTime(2020, 1, 1));
        var newest = f.Add("main", "A-1", new DateTime(2026, 1, 1));
        var middle = f.Add("main", "A-1", new DateTime(2023, 1, 1));
        f.Add("other", "A-1", new DateTime(2027, 1, 1));
        f.Add("main", "A-10", new DateTime(2027, 1, 1));

        var first = await f.Repository.FindOrdersByIdentifierAsync(" A-1 ", "main", 1, 2);

        Assert.Equal(3, first.Count);
        Assert.Equal(2, first.TotalPages);
        Assert.Equal(new[] { newest, middle }, first.Orders.Select(x => x.UniqueId));
        Assert.All(first.Orders, order =>
        {
            Assert.Equal("main", order.StoreAlias);
            Assert.True(string.IsNullOrEmpty(order.OrderInfo));
        });

        var second = await f.Repository.FindOrdersByIdentifierAsync("A-1", "main", 2, 2);
        Assert.Equal(oldest, Assert.Single(second.Orders).UniqueId);
    }

    [Fact]
    public async Task FindOrdersByIdentifierMatchesReferenceAndUniqueId()
    {
        using var f = new Database();
        var id = f.Add("main", "A-1", new DateTime(2026, 1, 1));
        int reference = f.Reference(id);

        var byReference = await f.Repository.FindOrdersByIdentifierAsync(reference.ToString(System.Globalization.CultureInfo.InvariantCulture), "main");
        var byId = await f.Repository.FindOrdersByIdentifierAsync(id.ToString(), "main");
        var foreign = await f.Repository.FindOrdersByIdentifierAsync(id.ToString(), "other");

        Assert.Equal(id, Assert.Single(byReference.Orders).UniqueId);
        Assert.Equal(id, Assert.Single(byId.Orders).UniqueId);
        Assert.Empty(foreign.Orders);
        Assert.Equal(0, foreign.Count);
    }

    [Theory]
    [InlineData("", "main")]
    [InlineData("  ", "main")]
    [InlineData("A-1", "")]
    public async Task FindOrdersByIdentifierReturnsNothingWithoutAnIdentifierOrStore(string identifier, string store)
    {
        using var f = new Database();
        f.Add("main", "A-1", new DateTime(2026, 1, 1));
        f.Add("", "A-1", new DateTime(2026, 1, 1));

        var result = await f.Repository.FindOrdersByIdentifierAsync(identifier, store);

        Assert.Empty(result.Orders);
        Assert.Equal(0, result.Count);
    }

    [Fact]
    public async Task FindOrdersByIdentifierRejectsInvalidPaging()
    {
        using var f = new Database();
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => f.Repository.FindOrdersByIdentifierAsync("A-1", "main", 0, 10));
        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(() => f.Repository.FindOrdersByIdentifierAsync("A-1", "main", 1, 0));
    }

    [Fact]
    public async Task GetStoreOrderReadsOnlyTheRequestedStore()
    {
        using var f = new Database();
        var id = f.Add("main", "A-1", new DateTime(2026, 1, 1));

        var order = await f.Repository.GetStoreOrderAsync(id, "main");

        Assert.NotNull(order);
        Assert.Equal(id, order.UniqueId);
        Assert.False(string.IsNullOrEmpty(order.OrderInfo));
        Assert.Null(await f.Repository.GetStoreOrderAsync(id, "other"));
        Assert.Null(await f.Repository.GetStoreOrderAsync(id, ""));
        Assert.Null(await f.Repository.GetStoreOrderAsync(Guid.NewGuid(), "main"));
        Assert.Null(await f.Repository.GetStoreOrderAsync(Guid.Empty, "main"));
    }

    [Fact]
    public async Task TypedSearchMatchesThePositionalOverload()
    {
        using var f = new Database();
        var date = new DateTime(2026, 1, 15);
        f.Add("main", "A-1", date.AddHours(1));
        f.Add("main", "A-2", date.AddHours(2));
        f.Add("main", "A-3", date.AddHours(3));
        f.Add("other", "B-1", date.AddHours(4));
        f.Add("main", "A-0", date.AddDays(-40));

        var positional = await f.Repository.SearchOrdersAsync(date, date, "", "main", "AllOrders",
            "", "", "", "", "", "", "", "", "2", "2");
        var typed = await f.Repository.SearchOrdersAsync(new OrderSearchQuery
        {
            Start = date,
            End = date,
            Store = "main",
            Page = 2,
            PageSize = 2,
        });

        Assert.Equal(3, typed.Count);
        Assert.Equal(positional.Count, typed.Count);
        Assert.Equal(2, typed.Page);
        Assert.Equal(2, typed.PageSize);
        Assert.Equal(positional.Orders.Select(x => x.UniqueId), typed.Orders.Select(x => x.UniqueId));
        Assert.Equal("A-1", Assert.Single(typed.Orders).OrderNumber);
    }

    [Fact]
    public async Task TypedSearchHonoursCancellation()
    {
        using var f = new Database();
        using var cancelled = new CancellationTokenSource();
        cancelled.Cancel();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => f.Repository.SearchOrdersAsync(
            new OrderSearchQuery { Start = DateTime.Today, End = DateTime.Today, Store = "main" }, cancelled.Token));
    }

    private sealed class Database : IDisposable
    {
        private readonly SqliteConnection _connection;
        private readonly DatabaseFactory _factory;

        public Database()
        {
            string connectionString = $"Data Source=manager-lookup-{Guid.NewGuid():N};Mode=Memory;Cache=Shared;Pooling=False";
            _connection = new SqliteConnection(connectionString);
            _connection.Open();
            var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["ConnectionStrings:umbracoDbDSN"] = connectionString,
                ["ConnectionStrings:umbracoDbDSN_ProviderName"] = "Microsoft.Data.Sqlite",
            }).Build();
            _factory = new DatabaseFactory(configuration, Mock.Of<IHostEnvironment>(x => x.ContentRootPath == AppContext.BaseDirectory));
            Repository = new ManagerRepository(NullLogger<ManagerRepository>.Instance, new Configuration(configuration), _factory, Mock.Of<IStoreService>());
            using var db = _factory.GetDatabase();
            db.CreateTable<OrderData>();
            db.CreateTable<OrderReview>();
        }

        public ManagerRepository Repository { get; }

        public Guid Add(string store, string orderNumber, DateTime created)
        {
            var id = Guid.NewGuid();
            using var db = _factory.GetDatabase();
            db.Insert(new OrderData
            {
                UniqueId = id,
                OrderNumber = orderNumber,
                OrderStatusCol = "Pending",
                StoreAlias = store,
                Currency = "en-US",
                CreateDate = created,
                TotalAmount = 10m,
                OrderInfo = "{\"CustomData\":{\"secret\":\"value\"}}",
            });
            return id;
        }

        public int Reference(Guid id)
        {
            using var db = _factory.GetDatabase();
            return db.OrderData.First(x => x.UniqueId == id).ReferenceId;
        }

        public void Dispose() => _connection.Dispose();
    }
}
