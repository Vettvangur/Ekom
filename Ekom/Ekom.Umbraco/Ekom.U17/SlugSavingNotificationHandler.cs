using Ekom.Cache;
using Ekom.Models;
using Ekom.Utilities;
using Newtonsoft.Json;
using Umbraco.Cms.Core.Events;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Notifications;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Extensions;

namespace Ekom.Umb;

internal sealed class SlugSavingNotificationHandler(
    IShortStringHelper shortStringHelper,
    IDataTypeService dataTypes,
    IPerStoreIndexedCache<IProduct> products) : INotificationAsyncHandler<ContentSavingNotification>
{
    public async Task HandleAsync(ContentSavingNotification notification, CancellationToken cancellationToken)
    {
        if (notification.Cancel) return;

        foreach (var content in notification.SavedEntities)
        {
            cancellationToken.ThrowIfCancellationRequested();
            if (content.ContentType.Alias is not ("ekmProduct" or "ekmCategory")
                || !content.HasProperty("updateSlug") || !content.GetValue<bool>("updateSlug")) continue;

            // Persist both changes in this save; do not recursively save or publish the content.
            content.SetValue("updateSlug", false);
            var rawTitle = content.GetValue<string>("title");
            if (string.IsNullOrWhiteSpace(rawTitle) || !content.HasProperty("slug")) continue;
            var title = JsonConvert.DeserializeObject<PropertyValue>(rawTitle);
            if (title == null) continue;

            var slugItems = new Dictionary<string, object>();
            var siblings = content.ContentType.Alias == "ekmProduct"
                ? products.Cache.Values.SelectMany(store => store.Values)
                    .Where(product => product.Key != content.Key
                        && product.Categories.Any(category => category.Id == content.ParentId)).ToList()
                : new List<IProduct>();

            foreach (var (key, value) in title.Values)
            {
                var text = value?.ToString();
                if (string.IsNullOrWhiteSpace(text)) continue;

                // As in the classic manager, fill missing slugs and normalize explicit slugs.
                var existing = content.GetProperty("slug", key);
                var slug = (string.IsNullOrWhiteSpace(existing) ? text : existing).ToUrlSegment(shortStringHelper);
                if (string.IsNullOrWhiteSpace(slug)) continue;
                var baseSlug = slug;
                var suffix = 2;
                while (siblings.Any(product => product.GetValue("slug", key) == slug))
                    slug = $"{baseSlug}-{suffix++}";
                if (slug != baseSlug)
                    notification.Messages.Add(new EventMessage("Duplicate Slug Found",
                        $"Slug was updated due to a conflict. Language/Store: {key}", EventMessageType.Warning));
                slugItems[key] = slug;
            }

            if (slugItems.Count == 0) continue;
            var property = content.Properties.First(property => property.Alias == "slug");
#if UMBRACO_18
            var dataType = await dataTypes.GetAsync(property.PropertyType.DataTypeKey).ConfigureAwait(false);
#else
            var dataType = dataTypes.GetDataType(property.PropertyType.DataTypeId);
            await Task.CompletedTask.ConfigureAwait(false);
#endif
            content.SetValue("slug", JsonConvert.SerializeObject(new PropertyValue
            {
                DtdGuid = dataType?.Key ?? Guid.Empty,
                Type = title.Type,
                Values = slugItems,
            }));
        }
    }
}
