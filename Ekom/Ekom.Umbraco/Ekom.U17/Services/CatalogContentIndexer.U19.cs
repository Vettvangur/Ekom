#if UMBRACO_19
using Ekom.Utilities;
using System.Text;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Extensions;

namespace Ekom.Umb.Services;

internal sealed class CatalogContentIndexer : IContentIndexer
{
    internal const string Identifier = "Ekom_Identifier";
    internal const string Published = "Ekom_Published";
    private static readonly string[] IdentifierAliases = ["sku", "barcode", "barcodes", "ean", "gtin"];

    internal static bool IsCatalogItem(string? alias) =>
        alias is "ekmProduct" or "ekmCategory" or "ekmProductVariant" or "ekmProductVariantGroup" or "ekmVariant";

    internal static string Normalize(string text) =>
        SearchHelper.RemoveDiacritics(text.Trim().Replace('Æ', 'æ').Replace('Þ', 'þ').Replace('Ð', 'ð'));

    // A single token even for punctuation-heavy SKUs. Keep leading zeroes and separators significant.
    internal static string IdentifierKey(string value) =>
        "id" + Convert.ToHexStringLower(Encoding.UTF8.GetBytes(value.Trim().ToUpperInvariant()));

    private static string? ReadProperty(IContentBase content, string alias, string? culture, bool published)
    {
        if (!content.HasProperty(alias)) return null;
        var value = content.GetValue(alias, culture, null, published)?.ToString();
        return culture != null && string.IsNullOrWhiteSpace(value)
            ? content.GetValue(alias, null, null, published)?.ToString()
            : value;
    }

    private static string[] ReadSynonyms(string? tags)
    {
        if (string.IsNullOrWhiteSpace(tags)) return [];
        // Split before normalization removes the separators. Tags never count as exact identifiers.
        return tags.Split([',', ';', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries)
            .Select(Normalize).Where(tag => tag.Length > 0).Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    public Task<IEnumerable<IndexField>> GetIndexFieldsAsync(
        IContentBase content, string?[] cultures, bool published, CancellationToken cancellationToken)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var fields = new List<IndexField>();
        if (content is not IContent document || !IsCatalogItem(content.ContentType.Alias))
            return Task.FromResult<IEnumerable<IndexField>>(fields);

        foreach (var culture in cultures)
        {
            var name = culture == null
                ? published ? document.PublishName : document.Name
                : published ? document.GetPublishName(culture) : document.GetCultureName(culture);
            var identifiers = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            foreach (var alias in IdentifierAliases)
            {
                var value = ReadProperty(content, alias, culture, published);
                if (string.IsNullOrWhiteSpace(value)) continue;

                if (alias == "barcodes")
                    identifiers.UnionWith(value.Split([',', ';', '\r', '\n'], StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries));
                else
                    identifiers.Add(value.Trim());
            }

            var texts = identifiers.Select(Normalize).ToList();
            if (!string.IsNullOrWhiteSpace(name)) texts.Add(Normalize(name));
            fields.Add(new IndexField(Identifier, new IndexValue
            {
                Keywords = identifiers.Select(IdentifierKey).ToArray(),
                TextsR1 = texts,
            }, culture, null));

            if (document.ContentType.Alias == "ekmProduct")
            {
                var synonyms = ReadSynonyms(ReadProperty(content, "searchTags", culture, published));
                if (synonyms.Length > 0)
                    fields.Add(new IndexField("Ekom_SearchTags", new IndexValue { TextsR2 = synonyms }, culture, null));
            }

            if (published)
                fields.Add(new IndexField(CatalogProductMatches.Partition,
                    new IndexValue { Keywords = CatalogProductMatches.PartitionKeys(document.Id) }, culture, null));

            var live = culture == null ? document.Published : document.IsCulturePublished(culture);
            fields.Add(new IndexField(Published, new IndexValue { Integers = [live ? 1 : 0] }, culture, null));
        }

        return Task.FromResult<IEnumerable<IndexField>>(fields);
    }
}
#endif
