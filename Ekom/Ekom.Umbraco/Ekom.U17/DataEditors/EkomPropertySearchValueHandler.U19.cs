#if UMBRACO_19
using Ekom.Umb.Services;
using System.Net;
using System.Text.Json;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Search.Indexing;
using Umbraco.Cms.Infrastructure.Search.PropertyValueHandlers;

namespace Ekom.DataEditors;

/// <summary>Indexes text stored inside Ekom's language/store property wrappers.</summary>
public sealed class EkomPropertySearchValueHandler(IHtmlIndexValueParser htmlParser) : IPropertyValueHandler
{
    public bool CanHandle(IPropertyType propertyType) => propertyType.PropertyEditorAlias == "Ekom.Property";

    public IEnumerable<IndexField> GetIndexFields(
        IProperty property, string? culture, string? segment, bool published, IContentBase contentContext)
    {
        var texts = ReadTexts(property.GetValue(culture, segment, published)?.ToString());
        if (texts.Count == 0) return Array.Empty<IndexField>();

        // Ekom's embedded languages/stores are not Umbraco content variants. Keep
        // their text on the owning variant so invariant products remain searchable.
        var value = new IndexValue { Texts = texts.ToArray() };
        if (property.Alias == "title" && CatalogContentIndexer.IsCatalogItem(contentContext.ContentType?.Alias))
            value = value with { TextsR2 = texts.Select(CatalogContentIndexer.Normalize).ToArray() };
        return [new IndexField(property.Alias, value, culture, segment)];
    }

    internal IReadOnlyList<string> ReadTexts(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw)) return Array.Empty<string>();

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(raw);
        }
        catch (JsonException)
        {
            // Legacy rich text may be stored directly, without the Ekom wrapper.
            var legacyTexts = new List<string>();
            if (raw.AsSpan().TrimStart().StartsWith("<")) AddHtmlText(raw, legacyTexts);
            return legacyTexts;
        }

        using (document)
        {
            var texts = new List<string>();
            var root = document.RootElement;
            if (root.ValueKind == JsonValueKind.Object && root.TryGetProperty("values", out var values)
                && values.ValueKind == JsonValueKind.Object)
            {
                foreach (var value in values.EnumerateObject()) AddText(value.Value, texts);
            }
            else
            {
                AddText(root, texts);
            }

            return texts;
        }
    }

    private void AddText(JsonElement value, List<string> texts)
    {
        if (value.ValueKind == JsonValueKind.Object && value.TryGetProperty("markup", out var markup))
            value = markup;
        if (value.ValueKind != JsonValueKind.String) return;

        AddHtmlText(value.GetString() ?? string.Empty, texts);
    }

    private void AddHtmlText(string html, List<string> texts)
    {
        var parsed = htmlParser.Parse(html);
        if (parsed == null) return;
        foreach (var group in new[] { parsed.TextsR1, parsed.TextsR2, parsed.TextsR3, parsed.Texts })
        {
            if (group != null) texts.AddRange(group.Where(text => !string.IsNullOrWhiteSpace(text)).Select(WebUtility.HtmlDecode));
        }
    }
}
#endif
