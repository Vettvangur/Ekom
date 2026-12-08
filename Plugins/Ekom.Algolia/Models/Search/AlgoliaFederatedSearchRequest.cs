using Algolia.Search.Models.Search;
using Ekom.Algolia.Models.Indexing;
using System.Text.Json;

namespace Ekom.Algolia.Models.Search;

public sealed class AlgoliaFederatedSearchRequest
{
    public required string StoreAlias { get; init; }
    public string? Locale { get; init; }
    public string? Currency { get; init; }
    public bool BypassCache { get; init; }
    public IReadOnlyCollection<AlgoliaFederatedSearchTarget> Targets { get; init; } = [];
}

public sealed class AlgoliaFederatedSearchTarget
{
    public required string Key { get; init; }
    public AlgoliaFederatedSearchTargetKind Kind { get; init; }
    public required SearchForHits Query { get; init; }
    public string? ContentIndexName { get; init; }
    public string? Culture { get; init; }

    /// <summary>
    /// The exact Algolia index to query. Used only by <see cref="AlgoliaFederatedSearchTargetKind.Custom"/>
    /// targets, for indexes that Ekom does not build or name.
    /// </summary>
    public string? IndexName { get; init; }
}

public enum AlgoliaFederatedSearchTargetKind
{
    Products,
    Categories,
    QuerySuggestions,
    Content,

    /// <summary>
    /// An index outside Ekom, named by <see cref="AlgoliaFederatedSearchTarget.IndexName"/>.
    /// Hits are returned as they are stored, under the target's key in
    /// <see cref="AlgoliaFederatedSearchResponse.Custom"/>.
    /// </summary>
    Custom
}

public sealed class AlgoliaFederatedSearchResponse
{
    public AlgoliaSearchResponse<AlgoliaQuerySuggestionRecord>? Suggestions { get; init; }
    public AlgoliaSearchResponse<AlgoliaProductRecord>? Products { get; init; }
    public AlgoliaSearchResponse<AlgoliaCategoryRecord>? Categories { get; init; }
    public IReadOnlyDictionary<string, AlgoliaSearchResponse<AlgoliaContentRecord>> Content { get; init; } = new Dictionary<string, AlgoliaSearchResponse<AlgoliaContentRecord>>();

    /// <summary>
    /// Results of <see cref="AlgoliaFederatedSearchTargetKind.Custom"/> targets, by target key.
    /// Each hit is the stored record: attribute name to JSON value.
    /// </summary>
    public IReadOnlyDictionary<string, AlgoliaSearchResponse<Dictionary<string, JsonElement>>> Custom { get; init; } = new Dictionary<string, AlgoliaSearchResponse<Dictionary<string, JsonElement>>>();
}
