using Algolia.Search.Models.Search;
using Ekom.Algolia;
using Ekom.Algolia.Models.Search;
using Ekom.Algolia.Services;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using Xunit;

namespace Ekom.Tests.Tests;

public class AlgoliaFederatedSearchCacheTests
{
    private const string CustomIndex = "primary.prod.site.medicines";

    [Fact]
    public async Task Repeated_Federated_Search_Is_Served_From_Cache()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        var first = await service.FederatedSearchAsync(Request("panodil"));
        var second = await service.FederatedSearchAsync(Request("panodil"));

        Assert.Single(client.Calls);
        Assert.Equal(3, client.Calls[0].Count);
        Assert.Same(first.Products, second.Products);
        Assert.Same(first.Categories, second.Categories);
        Assert.Same(first.Custom["medicines"], second.Custom["medicines"]);
    }

    [Fact]
    public async Task Only_Targets_Missing_From_Cache_Are_Sent()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        await service.FederatedSearchAsync(Request("panodil", includeCustom: false));
        var response = await service.FederatedSearchAsync(Request("panodil"));

        Assert.Equal(2, client.Calls.Count);
        Assert.Equal([CustomIndex], client.Calls[1]);
        Assert.NotNull(response.Products);
        Assert.NotNull(response.Categories);
        Assert.Equal(CustomIndex, response.Custom["medicines"].Hits[0]["index"].GetString());
    }

    [Fact]
    public async Task Federated_Search_Shares_Cache_With_Single_Index_Search()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        await service.FederatedSearchAsync(Request("panodil", includeCustom: false));
        await service.SearchProductsAsync(new AlgoliaSearchRequest
        {
            StoreAlias = "Store",
            Locale = "is-IS",
            Currency = "ISK",
            Query = new SearchForHits { Query = "panodil", HitsPerPage = 20 }
        });

        Assert.Single(client.Calls);
    }

    [Fact]
    public async Task Custom_Target_Returns_Stored_Records_Under_Its_Key()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        var response = await service.FederatedSearchAsync(Request("panodil"));

        var medicines = response.Custom["medicines"];
        Assert.Equal(1, medicines.TotalHits);
        Assert.Equal("1", medicines.Hits[0]["objectID"].GetString());
        Assert.Contains(CustomIndex, client.Calls[0]);
    }

    [Fact]
    public async Task Custom_Target_Without_Index_Name_Is_Skipped()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        var response = await service.FederatedSearchAsync(new AlgoliaFederatedSearchRequest
        {
            StoreAlias = "Store",
            Targets =
            [
                new AlgoliaFederatedSearchTarget
                {
                    Key = "medicines",
                    Kind = AlgoliaFederatedSearchTargetKind.Custom,
                    Query = new SearchForHits { Query = "panodil" }
                }
            ]
        });

        Assert.Empty(client.Calls);
        Assert.Empty(response.Custom);
    }

    [Fact]
    public async Task Bypass_Cache_Always_Queries()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        await service.FederatedSearchAsync(Request("panodil", bypassCache: true));
        await service.FederatedSearchAsync(Request("panodil", bypassCache: true));
        await service.FederatedSearchAsync(Request("panodil"));

        Assert.Equal(3, client.Calls.Count);
        Assert.All(client.Calls, call => Assert.Equal(3, call.Count));
    }

    [Fact]
    public async Task Disabled_Cache_Always_Queries()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client, cacheEnabled: false);

        await service.FederatedSearchAsync(Request("panodil"));
        await service.FederatedSearchAsync(Request("panodil"));

        Assert.Equal(2, client.Calls.Count);
    }

    [Fact]
    public async Task Empty_Results_Are_Not_Cached_When_Configured_Off()
    {
        var client = new RecordingQueryClient { ReturnHits = false };
        var service = CreateService(client, cacheEmptyResults: false);

        await service.FederatedSearchAsync(Request("zzzz"));
        await service.FederatedSearchAsync(Request("zzzz"));

        Assert.Equal(2, client.Calls.Count);
    }

    [Fact]
    public async Task Different_Queries_Do_Not_Share_Entries()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        await service.FederatedSearchAsync(Request("panodil"));
        await service.FederatedSearchAsync(Request("ibufen"));

        Assert.Equal(2, client.Calls.Count);
    }

    [Fact]
    public async Task User_Token_Does_Not_Split_The_Cache_By_Default()
    {
        var client = new RecordingQueryClient();
        var service = CreateService(client);

        await service.FederatedSearchAsync(Request("panodil", userToken: "visitor-a"));
        await service.FederatedSearchAsync(Request("panodil", userToken: "visitor-b"));

        Assert.Single(client.Calls);
    }

    private static AlgoliaFederatedSearchRequest Request(
        string query,
        bool includeCustom = true,
        bool bypassCache = false,
        string? userToken = null)
    {
        var targets = new List<AlgoliaFederatedSearchTarget>
        {
            new()
            {
                Key = "products",
                Kind = AlgoliaFederatedSearchTargetKind.Products,
                Query = new SearchForHits { Query = query, HitsPerPage = 20, UserToken = userToken }
            },
            new()
            {
                Key = "categories",
                Kind = AlgoliaFederatedSearchTargetKind.Categories,
                Query = new SearchForHits { Query = query, HitsPerPage = 20, UserToken = userToken }
            }
        };

        if (includeCustom)
        {
            targets.Add(new AlgoliaFederatedSearchTarget
            {
                Key = "medicines",
                Kind = AlgoliaFederatedSearchTargetKind.Custom,
                IndexName = CustomIndex,
                Query = new SearchForHits { Query = query, HitsPerPage = 6, UserToken = userToken }
            });
        }

        return new AlgoliaFederatedSearchRequest
        {
            StoreAlias = "Store",
            Locale = "is-IS",
            Currency = "ISK",
            BypassCache = bypassCache,
            Targets = targets
        };
    }

    private static AlgoliaSearchService CreateService(
        IAlgoliaQueryClient client,
        bool cacheEnabled = true,
        bool cacheEmptyResults = true)
    {
        var algoliaOptions = new AlgoliaOptions
        {
            ApplicationId = "app-id",
            AdminApiKey = "admin-key",
            SearchApiKey = "search-key",
            Enabled = true,
            Environment = "test"
        };
        algoliaOptions.Search.Enabled = true;
        algoliaOptions.Search.Products = true;
        algoliaOptions.Search.Categories = true;
        algoliaOptions.Search.Cache.Enabled = cacheEnabled;
        algoliaOptions.Search.Cache.CacheEmptyResults = cacheEmptyResults;

        var options = Options.Create(algoliaOptions);

        return new AlgoliaSearchService(
            client,
            new MemoryCache(new MemoryCacheOptions()),
            options,
            new AlgoliaStoreResolver(options, new ServiceCollection().BuildServiceProvider(), NullLogger<AlgoliaStoreResolver>.Instance),
            new IndexNameBuilder(options),
            new ContentIndexNameResolver(options),
            new AlgoliaSearchCacheKeyBuilder(new AlgoliaSearchCacheVersionProvider()),
            new NoUserTokenProvider(),
            NullLogger<AlgoliaSearchService>.Instance);
    }

    private sealed class NoUserTokenProvider : IAlgoliaUserTokenProvider
    {
        public string? GetUserToken() => null;

        public string? GetOrCreateUserToken() => null;
    }

    /// <summary>
    /// Records the index names of every request it receives and answers each query with one hit
    /// that names the index it came from.
    /// </summary>
    private sealed class RecordingQueryClient : IAlgoliaQueryClient
    {
        public List<List<string>> Calls { get; } = [];

        public bool ReturnHits { get; init; } = true;

        public Task<SearchResponses<T>> SearchAsync<T>(SearchMethodParams request, CancellationToken ct = default)
            where T : class
        {
            var queries = request.Requests.Select(x => x.AsSearchForHits()).ToList();
            Calls.Add(queries.Select(x => x.IndexName).ToList());

            var results = queries
                .Select(query => new SearchResult<T>(new SearchResponse<T>
                {
                    Hits = ReturnHits ? [Hit<T>(query.IndexName)] : [],
                    NbHits = ReturnHits ? 1 : 0,
                    NbPages = ReturnHits ? 1 : 0,
                    Page = 0,
                    HitsPerPage = query.HitsPerPage ?? 20,
                    Query = query.Query
                }))
                .ToList();

            return Task.FromResult(new SearchResponses<T>(results));
        }

        private static T Hit<T>(string indexName)
            where T : class
        {
            var json = System.Text.Json.JsonSerializer.Serialize(new Dictionary<string, object?>
            {
                ["objectID"] = "1",
                ["title"] = "Panodil",
                ["index"] = indexName
            });

            return System.Text.Json.JsonSerializer.Deserialize<T>(json, new System.Text.Json.JsonSerializerOptions(System.Text.Json.JsonSerializerDefaults.Web))!;
        }
    }
}
