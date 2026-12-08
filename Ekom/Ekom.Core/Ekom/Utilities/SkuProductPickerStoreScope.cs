using Ekom.Models;
using Ekom.Services;

namespace Ekom.Utilities;

internal sealed class SkuProductPickerStoreScope(INodeService nodes, IStoreService stores)
{
    internal IStore ResolveStore(Guid documentKey)
    {
        var document = nodes.NodeById(documentKey, true)
            ?? throw new InvalidOperationException("Save the document before selecting products.");
        var allStores = stores.GetAllStores().ToList();
        var path = document.Path.Split(',').Select(value => int.TryParse(value, out var id) ? id : -1).ToList();
        // Prefer the closest configured storefront root, never the backoffice request's domain.
        var matching = allStores.Where(store => store.StoreRootNodeId > 0 && path.Contains(store.StoreRootNodeId)).ToList();
        if (matching.Count > 0)
        {
            var closest = matching.Max(store => path.IndexOf(store.StoreRootNodeId));
            matching = matching.Where(store => path.IndexOf(store.StoreRootNodeId) == closest).ToList();
        }
        else
        {
            matching = BackofficeStoreAvailability.FilterEnabledStores(document,
                nodes.GetAllCatalogAncestors(document), allStores).ToList();
        }

        if (matching.Count != 1)
            throw new InvalidOperationException("The document must belong to one store to resolve product SKUs. Check its store root or catalog store settings.");
        return matching[0];
    }

    internal bool Contains(Guid productKey, IStore store)
    {
        var product = nodes.NodeById(productKey, true);
        return product != null && BackofficeStoreAvailability.FilterEnabledStores(product,
            nodes.GetAllCatalogAncestors(product), new[] { store }).Any();
    }
}
