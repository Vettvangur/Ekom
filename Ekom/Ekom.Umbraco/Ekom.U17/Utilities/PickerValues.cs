using Ekom.Models;
using Microsoft.Extensions.DependencyInjection;
using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Models.PublishedContent;
using Umbraco.Cms.Core.PropertyEditors.ValueConverters;
using Umbraco.Cms.Core.PublishedCache;
using Umbraco.Cms.Core.Routing;

namespace Ekom.Utilities;

internal static class PickerValues
{
    internal static bool Supports<T>() =>
        typeof(T) == typeof(Link) || typeof(T) == typeof(IEnumerable<Link>) ||
        typeof(T) == typeof(MediaWithCrops) || typeof(T) == typeof(IEnumerable<MediaWithCrops>);

    internal static bool TryReadWrapped<T>(INodeEntity node, string property, string? alias, out T? result)
    {
        result = default;
        if (node.Properties is not { } properties ||
            !properties.TryGetValue(property, out var raw) ||
            !raw.AsSpan().TrimStart().StartsWith("{", StringComparison.Ordinal))
            return false;

        try
        {
            using var document = JsonDocument.Parse(raw);
            var root = document.RootElement;
            if (!root.TryGetProperty("values", out var values) && !root.TryGetProperty("Values", out values))
                return false;

            // Never fall back to another language or the published wrapper for an empty selection.
            var item = default(JsonElement);
            if (values.ValueKind == JsonValueKind.Object && !StringExtension.TrySelectPropertyValue(values, alias, out item))
            {
                // Duplicate aliases require the regular Ekom reader's exact-match rules.
                result = ReadRaw<T>(node.GetValue(property, alias));
                return true;
            }

            result = item.ValueKind == JsonValueKind.String
                ? ReadRaw<T>(item.GetString())
                : ConvertSelection<T>(item);
        }
        catch (JsonException)
        {
            result = ConvertSelection<T>(default);
        }

        return true;
    }

    // Older editor versions can store the entire picker as a JSON string.
    internal static T? ReadRaw<T>(string? raw)
    {
        if (string.IsNullOrWhiteSpace(raw))
            return ConvertSelection<T>(default);

        if (raw.StartsWith("umb://media/", StringComparison.OrdinalIgnoreCase))
            return ConvertSelection<T>(JsonSerializer.SerializeToElement(raw));

        try
        {
            using var document = JsonDocument.Parse(raw);
            return ConvertSelection<T>(document.RootElement);
        }
        catch (JsonException)
        {
            return ConvertSelection<T>(default);
        }
    }

    private static T? ConvertSelection<T>(JsonElement value)
    {
        if (typeof(T) == typeof(Link) || typeof(T) == typeof(IEnumerable<Link>))
            return (T?)ReadItems(value, typeof(T) == typeof(Link), ReadLink);

        return (T?)ReadItems(value, typeof(T) == typeof(MediaWithCrops), ReadMedia);
    }

    private static object? ReadItems<T>(JsonElement value, bool single, Func<JsonElement, T?> read) where T : class
    {
        if (value.ValueKind != JsonValueKind.Array)
        {
            var item = read(value);
            if (single)
                return item;
            return item == null ? Array.Empty<T>() : new[] { item };
        }

        List<T>? items = null;
        foreach (var entry in value.EnumerateArray())
        {
            var item = read(entry);
            if (item == null)
                continue;
            if (single)
                return item;

            (items ??= []).Add(item);
        }

        if (single)
            return null;
        return items is null ? Array.Empty<T>() : items;
    }

    private static Link? ReadLink(JsonElement item)
    {
        if (item.ValueKind != JsonValueKind.Object)
            return null;

        var url = Text(item, "url", "Url");
        var udi = ParseUdi(Text(item, "udi", "Udi"));
        var linkType = GetLinkType(item, udi);
        if (udi == null && linkType != LinkType.External && Guid.TryParse(Text(item, "unique", "Unique"), out var key) && key != Guid.Empty)
        {
            var entityType = linkType == LinkType.Media ? Constants.UdiEntityType.Media : Constants.UdiEntityType.Document;
            udi = new GuidUdi(entityType, key);
        }

        // Resolve references at read time. The editor URL can be "#" or a route from before a move.
        if (udi != null && linkType != LinkType.External && Configuration.Resolver?.GetService<IPublishedUrlProvider>() is { } urls)
        {
            var culture = Text(item, "culture", "Culture");
            url = linkType == LinkType.Media
                ? urls.GetMediaUrl(udi.Guid, culture: culture)
                : urls.GetUrl(udi.Guid, culture: culture);
        }

        if (string.IsNullOrWhiteSpace(url) || url == "#")
            return null;

        return new Link
        {
            Name = Text(item, "name", "Name"),
            Target = Text(item, "target", "Target"),
            Type = linkType,
            Udi = udi,
            Url = url + Text(item, "queryString", "QueryString"),
        };
    }

    private static LinkType GetLinkType(JsonElement item, GuidUdi? udi)
    {
        var name = udi?.EntityType;
        if (name == null && (item.TryGetProperty("type", out var type) || item.TryGetProperty("Type", out type)))
        {
            // A serialized Link may use its numeric enum instead of a picker entity name.
            if (type.ValueKind == JsonValueKind.Number && type.TryGetInt32(out var number) && Enum.IsDefined((LinkType)number))
                return (LinkType)number;

            if (type.ValueKind == JsonValueKind.String)
                name = type.GetString();
        }

        return name switch
        {
            "document" or "content" or "Content" => LinkType.Content,
            "media" or "Media" => LinkType.Media,
            _ => LinkType.External,
        };
    }

    private static MediaWithCrops? ReadMedia(JsonElement item)
    {
        Guid key;
        if (item.ValueKind == JsonValueKind.Object && Guid.TryParse(Text(item, "mediaKey", "MediaKey"), out var mediaKey))
        {
            // "key" identifies this picker entry, not the media node.
            key = mediaKey;
        }
        else
        {
            var reference = item.ValueKind == JsonValueKind.String ? item.GetString() : Text(item, "udi", "Udi");
            if (ParseUdi(reference) is not { EntityType: Constants.UdiEntityType.Media } media)
                return null;
            key = media.Guid;
        }

        if (key == Guid.Empty || Configuration.Resolver?.GetService<IPublishedMediaCache>()?.GetById(false, key) is not { } content)
            return null;

        ImageCropperValue? crops = null;
        if (item.ValueKind == JsonValueKind.Object)
        {
            try
            {
                crops = item.Deserialize<ImageCropperValue>(JsonSerializerOptions.Web);
            }
            catch (JsonException)
            {
                // Malformed crop data on one entry must not drop the rest of a multi-picker.
                return null;
            }
        }

        return new MediaWithCrops(content, Configuration.Resolver.GetRequiredService<IPublishedValueFallback>(), crops ?? new ImageCropperValue());
    }

    private static GuidUdi? ParseUdi(string? value) =>
        !string.IsNullOrEmpty(value) && UdiParser.TryParse(value, out var udi) ? udi as GuidUdi : null;

    // Legacy serialized Link objects can have PascalCase property names.
    private static string? Text(JsonElement item, string name, string legacyName) =>
        item.ValueKind == JsonValueKind.Object &&
        (item.TryGetProperty(name, out var value) || item.TryGetProperty(legacyName, out value)) &&
        value.ValueKind == JsonValueKind.String ? value.GetString() : null;
}
