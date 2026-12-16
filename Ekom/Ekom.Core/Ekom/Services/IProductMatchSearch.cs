using Ekom.Models;

namespace Ekom.Services;

// Optional for providers that can group variants before the store's product filters and paging.
// A null result signals a provider failure. An empty list is a successful search.
internal interface IProductMatchSearch
{
    bool UsesProductPaging(SearchRequest request);
    Task<IReadOnlyList<int>?> GetProductMatchesAsync(SearchRequest request, CancellationToken ct);
}
