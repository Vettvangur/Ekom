using Ekom.API;
using Ekom.Events;
using Ekom.Models;
using Ekom.Models.Import;
using Ekom.Services;
using Ekom.Utilities;
using Microsoft.Extensions.Logging;
using Newtonsoft.Json;
using System.Diagnostics;
using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Serialization;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Sync;
using Umbraco.Cms.Core.Web;
using Umbraco.Cms.Infrastructure.Persistence.Querying;
using Umbraco.Cms.Infrastructure.Scoping;
using Umbraco.Cms.Infrastructure.Sync;
using Umbraco.Extensions;
using static Ekom.Events.ImportEvents;


namespace Ekom.Umb.Services;

public class ImportService : IImportService
{
    private readonly IUmbracoContextFactory _umbracoContextFactory;
    private readonly IContentService _contentService;
    private readonly IContentTypeService _contentTypeService;
    private readonly IScopeProvider _scopeProvider;
    private readonly IServerMessenger _serverMessenger;
    private readonly ImportMediaService _importMediaService;
    private readonly ILogger<ImportService> _logger;
    private readonly Stock _stock;
    private readonly Warehouse _warehouse;
    private readonly INodeService _nodeService;

    private IContentType? productContentType;
    private IContentType? productVariantGroupContentType;
    private IContentType? productVariantContentType;
    private IContentType? categoryContentType;
    private IContentType? catalogContentType;
    private IContent? umbracoRootContent;

    private List<ImportCategory> categoriesSaved;
    private List<ImportProduct> productsSaved;
    private List<ImportVariant> variantsSaved;
    private List<ImportVariantGroup> variantGroupsSaved;

    private int categoriesDeleted = 0;
    private int productDeleted = 0;
    private int variantDeleted = 0;
    private int variantGroupDeleted = 0;

    private static readonly object _syncLock = new object();
    private static bool _isSyncRunning = false;

    public ImportService(
        IUmbracoContextFactory umbracoContextFactory,
        IContentService contentService,
        IContentTypeService contentTypeService,
        IScopeProvider scopeProvider,
        IServerMessenger serverMessenger,
        ILogger<ImportService> logger,
        Stock stock,
        Warehouse warehouse,
        ImportMediaService importMediaService,
        INodeService nodeService)
    {
        _umbracoContextFactory = umbracoContextFactory;
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _scopeProvider = scopeProvider;
        _serverMessenger = serverMessenger;
        _logger = logger;
        _stock = stock;
        _warehouse = warehouse;
        _importMediaService = importMediaService;
        _nodeService = nodeService;
    }

    public void FullSync(ImportData data, Guid? parentKey = null, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Full Sync running. ParentKey: {(parentKey.HasValue ? parentKey.Value.ToString() : "None")}, SyncUser: {syncUser}, Categories: {(data.Categories != null ?  (data.Categories.Count + data.Categories.SelectMany(x => x.SubCategories).Count()) : 0)} Products: {data.Products.Count}");

        BeginSync("Full Sync");

        try
        {
            var stopwatchTotal = Stopwatch.StartNew();

            using var backgroundScope = new BackgroundScope(_serverMessenger);
            using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
            using var importSaveScope = ImportSaveScope.Begin();

            GetInitialData(parentKey);

            var allEkomNodes = GetAllEkomNodes();

            ArgumentNullException.ThrowIfNull(umbracoRootContent);
            var allUmbracoCategories = allEkomNodes
                .Where(x => x.ContentType.Alias == "ekmCategory").ToList();

            var allUmbracoProducts = allEkomNodes.Where(x => x.ContentType.Alias == "ekmProduct")
                .ToList();

            var allUmbracoMedia = data.MediaRootKey == Guid.Empty
                ? new List<IMedia>()
                : _importMediaService.GetUmbracoMediaFiles(_importMediaService.GetRootMedia(data.MediaRootKey));
            var mediaIndex = new ImportMediaIndex(allUmbracoMedia);

            var recycleBinNode = data.RecycleBinKey.HasValue ? _contentService.GetById(data.RecycleBinKey.Value) : null;
            var productProcessNode = data.ProductProcessKey.HasValue ? _contentService.GetById(data.ProductProcessKey.Value) : null;
            var allImportCategories = GetAllCategories(data);
            var syncProgress = new ImportSyncProgressTracker((allImportCategories?.Count ?? 0) + data.Products.Count);

            var stopwatch = Stopwatch.StartNew();

            var snapshot = new ImportContentSnapshot(allEkomNodes);
            snapshot.Register(allUmbracoCategories);
            snapshot.Register(allUmbracoProducts);
            // Categories missing from the feed are deleted after the product step. Deleting a category
            // deletes everything under it, so products that the feed moved elsewhere must be moved first.
            var categoriesAwaitingDelete = new List<IContent>();
            IterateCategoryTreeCore(data.Categories, allImportCategories, allUmbracoCategories, allUmbracoMedia, mediaIndex, umbracoRootContent, syncUser, true, syncProgress, snapshot, categoriesAwaitingDelete);
            var pendingCategoryDeletes = HideCategoriesAwaitingDelete(categoriesAwaitingDelete, allUmbracoCategories, allImportCategories);

            _logger.LogInformation("IterateCategoryTree took {Duration} seconds", (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"));

            stopwatch.Stop();

            stopwatch.Restart();

            IterateProductTree(data.Products, allEkomNodes, allUmbracoProducts, allUmbracoCategories, allUmbracoMedia, mediaIndex, syncUser, true, recycleBinNode, productProcessNode, progress: syncProgress);

            DeleteCategoriesAwaitingDelete(pendingCategoryDeletes, data.Products, allUmbracoProducts, allUmbracoCategories, syncUser);

            _logger.LogInformation("IterateProductTree took {Duration} seconds", (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"));

            stopwatch.Stop();

            FlushPendingStock();
            OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.FullSync)).GetAwaiter().GetResult();

            stopwatchTotal.Stop();

            var groupedFailedProducts = productsSaved
                .Where(x => x.Exception != null)
                .GroupBy(x => x.Exception.Message);

            foreach (var group in groupedFailedProducts)
            {
                var exceptionMessage = group.Key;
                var productSKUs = string.Join(", ", group.Select(x => x.SKU));

                _logger.LogError(
                    "Failed to save {count} Products with the same error: {exceptionMessage}. SKUs: {productSKUs}",
                    group.Count(),
                    exceptionMessage,
                    productSKUs
                );
            }

            _logger.LogInformation(
                "Full Sync took {Duration} seconds. Categories Saved: {categoriesCount} Products Saved: {productsCount} Products With Error: {productsErrorCount} Variants Saved: {variantsCount} VariantsGroups Saved: {variantGroupsCount} Categories Deleted: {categoriesDeleted} Products Deleted: {productDeleted} Variants Deleted: {variantDeleted} VariantsGroups Deleted: {variantGroupDeleted}",
                (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"), categoriesSaved.Count, productsSaved.Count(x => x.Exception == null), productsSaved.Count(x => x.Exception != null), variantsSaved.Count, variantGroupsSaved.Count, categoriesDeleted, productDeleted, variantDeleted, variantGroupDeleted);

        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Full Sync failed");
            throw;
        }
        finally
        {
            FlushPendingStock();
            EndSync();
        }
    }

    public void MoveSync(ImportData data, Guid? parentKey = null, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Move Sync running. ParentKey: {(parentKey.HasValue ? parentKey.Value.ToString() : "None")}, SyncUser: {syncUser}, Categories: {(data.Categories != null ? (data.Categories.Count + data.Categories.SelectMany(x => x.SubCategories).Count()) : 0)} Products: {data.Products.Count}");

        BeginSync("Move Sync");

        try
        {
            var stopwatchTotal = Stopwatch.StartNew();

            using var backgroundScope = new BackgroundScope(_serverMessenger);
            using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
            using var importSaveScope = ImportSaveScope.Begin();

            GetInitialData(parentKey);

            var allEkomNodes = GetAllEkomNodes();

            ArgumentNullException.ThrowIfNull(umbracoRootContent);

            var allUmbracoCategories = allEkomNodes
                .Where(x => x.ContentType.Alias == "ekmCategory").ToList();


            var stopwatch = Stopwatch.StartNew();

            var snapshot = new ImportContentSnapshot(allEkomNodes);
            snapshot.Register(allUmbracoCategories);
            MoveCategoryTreeCore(data.Categories, GetAllCategories(data), allUmbracoCategories, umbracoRootContent, syncUser, snapshot);

            _logger.LogInformation("Move Category Tree took {Duration} seconds", (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"));

            stopwatch.Stop();
            stopwatchTotal.Stop();

            var groupedFailedProducts = productsSaved
                .Where(x => x.Exception != null)
                .GroupBy(x => x.Exception.Message);


            _logger.LogInformation(
                "Move Sync took {Duration} seconds. Categories Saved: {categoriesCount} Products Saved: {productsCount} Products With Error: {productsErrorCount} Variants Saved: {variantsCount} VariantsGroups Saved: {variantGroupsCount} Categories Deleted: {categoriesDeleted} Products Deleted: {productDeleted} Variants Deleted: {variantDeleted} VariantsGroups Deleted: {variantGroupDeleted}",
                (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"), categoriesSaved.Count, productsSaved.Where(x => x.Exception == null).Count(), productsSaved.Where(x => x.Exception != null).Count(), variantsSaved.Count, variantGroupsSaved.Count, categoriesDeleted, productDeleted, variantDeleted, variantGroupDeleted);

        }
        catch (Exception ex)
        {
            _logger.LogCritical(ex, "Move Sync failed");
            throw;
        }
        finally
        {
            FlushPendingStock();
            EndSync();
        }
    }

    public void CategorySync(ImportData data, Guid parentKey, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        BeginSync("Category Sync");

        try
        {
            CategorySyncCore(data, parentKey, syncUser);
        }
        finally
        {
            FlushPendingStock();
            EndSync();
        }
    }

    private void CategorySyncCore(ImportData data, Guid parentKey, int syncUser)
    {
        var categoryCount = GetAllCategories(data)?.Count ?? 0;
        var productCount = data.Products?.Count ?? 0;
        var syncProgress = new ImportSyncProgressTracker(categoryCount + productCount);
        _logger.LogInformation(
            "Category Sync running. ParentKey: {ParentKey}, SyncUser: {SyncUser}, Categories: {CategoryCount} Products: {ProductCount}",
            parentKey,
            syncUser,
            categoryCount,
            productCount);

        var stopwatch = Stopwatch.StartNew();

        using var backgroundScope = new BackgroundScope(_serverMessenger);
        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var allEkomNodes = GetAllEkomNodes();

        var allUmbracoCategories = allEkomNodes.Where(x => x.ContentType.Alias == "ekmCategory").ToList();
        var allUmbracoProducts = allEkomNodes.Where(x => x.ContentType.Alias == "ekmProduct").ToList();

        var allUmbracoMedia = data.MediaRootKey == Guid.Empty
            ? new List<IMedia>()
            : _importMediaService.GetUmbracoMediaFiles(_importMediaService.GetRootMedia(data.MediaRootKey));
        var mediaIndex = new ImportMediaIndex(allUmbracoMedia);

        var recycleBinNode = data.RecycleBinKey.HasValue ? _contentService.GetById(data.RecycleBinKey.Value) : null;
        var productProcessNode = data.ProductProcessKey.HasValue ? _contentService.GetById(data.ProductProcessKey.Value) : null;

        var snapshot = new ImportContentSnapshot(allEkomNodes);
        snapshot.Register(allUmbracoCategories);
        snapshot.Register(allUmbracoProducts);
        IterateCategoryTreeCore(data.Categories, new List<ImportCategory>(), allUmbracoCategories, allUmbracoMedia, mediaIndex, umbracoRootContent, syncUser, false, syncProgress, snapshot);

        if (data.Products != null && data.Products.Any())
        {
            IterateProductTree(data.Products, allEkomNodes, allUmbracoProducts, allUmbracoCategories, allUmbracoMedia, mediaIndex, syncUser, true, recycleBinNode, productProcessNode, progress: syncProgress);
        }

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.CategorySync)).GetAwaiter().GetResult();

        stopwatch.Stop();

        _logger.LogInformation(
            "Category Sync took {Duration} seconds. Parent {parentKey} Categories Saved: {categoriesCount} Products Saved: {productsCount} Products With Error: {productsErrorCount} Variants Saved: {variantsCount} VariantsGroups Saved: {variantGroupsCount} Categories Deleted: {categoriesDeleted} Products Deleted: {productDeleted} Variants Deleted: {variantDeleted} VariantsGroups Deleted: {variantGroupDeleted}",
            (stopwatch.ElapsedMilliseconds / 1000.0).ToString("F2"), parentKey, categoriesSaved.Count, productsSaved.Count(x => x.Exception == null), productsSaved.Count(x => x.Exception != null), variantsSaved.Count, variantGroupsSaved.Count, categoriesDeleted, productDeleted, variantDeleted, variantGroupDeleted);

    }

    private void BeginSync(string syncName)
    {
        lock (_syncLock)
        {
            if (_isSyncRunning)
            {
                _logger.LogError("{SyncName} cannot start because another import sync is already in progress.", syncName);
                throw new InvalidOperationException("Sync is already in progress.");
            }

            _isSyncRunning = true;
        }
    }

    private static void EndSync()
    {
        lock (_syncLock)
        {
            _isSyncRunning = false;
        }
    }

    public void ProductSync(ImportProduct importProduct, Guid? parentKey, Guid mediaRootKey, int syncUser = -1, bool forceUpdate = false)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Product Sync running. SKU: {importProduct.SKU}, SyncUser: {syncUser}");

        using var backgroundScope = new BackgroundScope(_serverMessenger);
        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var allUmbracoCategories = GetContentByIdentifiers(categoryContentType, importProduct.Categories);
        var primaryCategory = importProduct.Categories
            .Select(identifier => allUmbracoCategories.FirstOrDefault(category => category.GetValue<string>(Configuration.ImportAliasIdentifier) == identifier))
            .FirstOrDefault(category => category != null);
        var allUmbracoProducts = importProduct.PreservePrimaryCategory
            ? GetContentByIdentifiers(productContentType, new[] { importProduct.Identifier })
            : primaryCategory == null
                ? new List<IContent>()
                : GetContentByIdentifiers(productContentType, new[] { importProduct.Identifier }, primaryCategory.Id);
        var existingProduct = allUmbracoProducts.FirstOrDefault();
        var allEkomNodes = GetProductSyncNodes(allUmbracoCategories, existingProduct);

        var rootUmbracoMediafolder = _importMediaService.GetRootMedia(mediaRootKey);

        var allUmbracoMedia = GetProductSyncMedia(rootUmbracoMediafolder, importProduct);
        var mediaIndex = new ImportMediaIndex(allUmbracoMedia, CreateMediaResolver(rootUmbracoMediafolder));

        IterateProductTree(new List<ImportProduct> { importProduct }, allEkomNodes, allUmbracoProducts, allUmbracoCategories, allUmbracoMedia, mediaIndex, syncUser, false, forceUpdate: forceUpdate);

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.ProductSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Product Sync finished ProductKey: {SKU}", importProduct.SKU);
    }
    public void VariantGroupSync(ImportVariantGroup importVariantGroup, Guid parentKey, Guid mediaRootKey, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Variant Group Sync running. SKU: {importVariantGroup.Identifier}, SyncUser: {syncUser}");

        using var backgroundScope = new BackgroundScope(_serverMessenger);
        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var rootUmbracoMediafolder = _importMediaService.GetRootMedia(mediaRootKey);

        var allUmbracoMedia = GetVariantGroupSyncMedia(rootUmbracoMediafolder, importVariantGroup);
        var mediaIndex = new ImportMediaIndex(allUmbracoMedia, CreateMediaResolver(rootUmbracoMediafolder));

        var allEkomNodes = GetAllEkomNodes();

        IterateVariantGroups(new List<ImportVariantGroup> { importVariantGroup }, umbracoRootContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser);

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.VariantGroupSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Product Variant Group finished: {SKU}", importVariantGroup.Identifier);
    }
    public void VariantSync(ImportVariant importVariant, Guid parentKey, Guid mediaRootKey, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Variant Sync running. SKU: {importVariant.SKU}, SyncUser: {syncUser}");

        using var backgroundScope = new BackgroundScope(_serverMessenger);
        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var rootUmbracoMediafolder = _importMediaService.GetRootMedia(mediaRootKey);

        var allUmbracoMedia = GetVariantSyncMedia(rootUmbracoMediafolder, importVariant);
        var mediaIndex = new ImportMediaIndex(allUmbracoMedia, CreateMediaResolver(rootUmbracoMediafolder));

        var allEkomNodes = GetAllEkomNodes();

        IterateVariants(new List<ImportVariant> { importVariant }, umbracoRootContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser, false);

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.VariantSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Product Variant finished: {SKU}", importVariant.SKU);
    }
    public void ProductUpdateSync(ImportProduct importProduct, Guid? parentKey, Guid mediaRootKey, int syncUser = -1, bool forceUpdate = false)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        _logger.LogInformation($"Product Update Sync running. SKU: {importProduct.SKU}, SyncUser: {syncUser}");

        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        _ = _importMediaService.GetRootMedia(mediaRootKey);

        var allUmbracoCategories = GetContentByIdentifiers(categoryContentType, importProduct.Categories);

        var product = GetContentByIdentifiers(productContentType, new[] { importProduct.Identifier }).FirstOrDefault();

        if (product == null)
        {
            throw new ArgumentNullException(nameof(product), $"Product is null. Identifier: {importProduct.Identifier} SKU: {importProduct.SKU} ParentKey: {parentKey}");
        }

        if (!IsProductExcludedFromImport(importProduct, product))
        {
            SaveProduct(product, importProduct, allUmbracoCategories, null, null, false, syncUser, forceUpdate: forceUpdate);
        }

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.ProductUpdateSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Product Update Sync finished ProductKey: {SKU} ProductId: {Id}", importProduct.SKU, product.Id);
    }
    public void VariantUpdateSync(ImportVariant importVariant, Guid? parentKey, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        ArgumentNullException.ThrowIfNull(importVariant);

        _logger.LogInformation($"Variant Update Sync running. SKU: {importVariant.SKU}, SyncUser: {syncUser}");

        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var variant = GetUpdateSyncContent(productVariantContentType, importVariant.Identifier);

        if (variant == null)
        {
            throw new ArgumentNullException(nameof(variant), $"Variant is null. Identifier: {importVariant.Identifier} SKU: {importVariant.SKU} ParentKey: {parentKey}");
        }

        SaveVariant(variant, importVariant, null, null, false, syncUser);

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.VariantUpdateSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Variant Update Sync finished VariantSku: {SKU} ProductId: {Id}", importVariant.SKU, variant.Id);
    }
    public void CategoryUpdateSync(ImportCategory importCategory, Guid? parentKey, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        ArgumentNullException.ThrowIfNull(importCategory);

        _logger.LogInformation($"Category Update Sync running. SKU: {importCategory.SKU}, SyncUser: {syncUser}");

        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        GetInitialData(parentKey);

        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var category = GetUpdateSyncContent(categoryContentType, importCategory.Identifier);

        if (category == null)
        {
            throw new ArgumentNullException(nameof(category), $"Category is null. Identifier: {importCategory.Identifier} SKU: {importCategory.SKU} ParentKey: {parentKey}");
        }

        SaveCategory(category, importCategory, null, null, false, syncUser);

        FlushPendingStock();
        OnSyncFinished(this, new ImportSyncFinishedEventArgs(categoriesSaved, productsSaved, variantsSaved, variantGroupsSaved, ImportSyncType.VariantUpdateSync)).GetAwaiter().GetResult();

        _logger.LogInformation("Category Update Sync finished {SKU} CategoryId: {Id}", importCategory.SKU, category.Id);
    }
    public void SyncProductMedia(string identifier, List<IImportMedia> medias, Guid mediaRootKey, ImportMediaTypes mediaType, ImportMediaContentTypes mediaContentType, int syncUser = -1)
        => SyncProductMedia(identifier, medias, mediaRootKey, mediaType, mediaContentType, replaceExisting: false, syncUser: syncUser);

    public void SyncProductMedia(string identifier, List<IImportMedia> medias, Guid mediaRootKey, ImportMediaTypes mediaType, ImportMediaContentTypes mediaContentType, bool replaceExisting, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        ArgumentException.ThrowIfNullOrEmpty(identifier);
        if (replaceExisting) ValidateReplacementMedia(medias);

        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        productContentType = _contentTypeService.Get("ekmProduct");

        var rootUmbracoMediafolder = _importMediaService.GetRootMedia(mediaRootKey);

        var umbracoProduct = GetMediaSyncContent(productContentType, identifier);

        ArgumentNullException.ThrowIfNull(umbracoProduct);

        var allUmbracoMedia = GetMediaSyncMedia(rootUmbracoMediafolder, umbracoProduct, medias, mediaContentType);

        ImportSingleMedia(umbracoProduct, medias, allUmbracoMedia, new ImportMediaIndex(allUmbracoMedia), mediaType, mediaContentType, true, syncUser, replaceExisting);
    }
    public void SyncVariantMedia(string identifier, List<IImportMedia> medias, Guid mediaRootKey, ImportMediaTypes mediaType, ImportMediaContentTypes mediaContentType, int syncUser = -1)
        => SyncVariantMedia(identifier, medias, mediaRootKey, mediaType, mediaContentType, replaceExisting: false, syncUser: syncUser);

    public void SyncVariantMedia(string identifier, List<IImportMedia> medias, Guid mediaRootKey, ImportMediaTypes mediaType, ImportMediaContentTypes mediaContentType, bool replaceExisting, int syncUser = -1)
    {
        using var uiCultureScope = new ImportUiCultureScope();
        ArgumentException.ThrowIfNullOrEmpty(identifier);
        if (replaceExisting) ValidateReplacementMedia(medias);

        using var contextReference = _umbracoContextFactory.EnsureUmbracoContext();
        using var importSaveScope = ImportSaveScope.Begin();

        productVariantContentType = _contentTypeService.Get("ekmProductVariant");

        var umbracoVariant = GetMediaSyncContent(productVariantContentType, identifier);

        ArgumentNullException.ThrowIfNull(umbracoVariant);

        var rootUmbracoMediafolder = _importMediaService.GetRootMedia(mediaRootKey);

        var allUmbracoMedia = GetMediaSyncMedia(rootUmbracoMediafolder, umbracoVariant, medias, mediaContentType);

        ImportSingleMedia(umbracoVariant, medias, allUmbracoMedia, new ImportMediaIndex(allUmbracoMedia), mediaType, mediaContentType, true, syncUser, replaceExisting);
    }
    private void MoveCategoryTree(List<ImportCategory>? importCategories, List<ImportCategory>? allImportCategories, List<IContent> allUmbracoCategories, IContent? parentContent, int syncUser)
        => MoveCategoryTreeCore(importCategories, allImportCategories, allUmbracoCategories, parentContent, syncUser, new ImportContentSnapshot(allUmbracoCategories));

    private void MoveCategoryTreeCore(List<ImportCategory>? importCategories, List<ImportCategory>? allImportCategories, List<IContent> allUmbracoCategories, IContent? parentContent, int syncUser, ImportContentSnapshot snapshot)
    {

        if (parentContent == null || importCategories == null || allImportCategories == null)
        {
            return;
        }

        foreach (var importCategory in importCategories)
        {
            var content = GetOrCreateContent(categoryContentType, allUmbracoCategories, importCategory.NodeName, importCategory.Identifier, parentContent, syncUser, out bool create);

            if (content == null)
            {
                continue;
            }

            if (create)
            {
                allUmbracoCategories.Add(content);
                snapshot.Include(content);
            }


            var newParent = string.IsNullOrEmpty(importCategory.ParentIdentifier) ? umbracoRootContent : allUmbracoCategories.FirstOrDefault(x => x.GetValue<string>(Configuration.ImportAliasIdentifier) == importCategory.ParentIdentifier);

            if (newParent != null && newParent.Id != content.ParentId)
            {
                _logger.LogInformation($"Category moved. Id: {content.Id} Name: {content.Name} Old Parent: {content.ParentId} New Parent: {newParent.Id} ParentIdentifier: {importCategory.ParentIdentifier}");


                var oldParentId = content.ParentId;
                MoveContent(content, newParent.Id, syncUser);
                snapshot.Moved(content, oldParentId);
                snapshot.RefreshDescendants(_contentService, content.Id);
            }

            MoveCategoryTreeCore(importCategory.SubCategories, allImportCategories, allUmbracoCategories, content, syncUser, snapshot);
        }
    }
    private void IterateCategoryTree(List<ImportCategory>? importCategories, List<ImportCategory>? allImportCategories, List<IContent> allUmbracoCategories, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, IContent? parentContent, int syncUser, bool delete = true, ImportSyncProgressTracker? progress = null)
        => IterateCategoryTreeCore(importCategories, allImportCategories, allUmbracoCategories, allUmbracoMedia, mediaIndex, parentContent, syncUser, delete, progress, new ImportContentSnapshot(allUmbracoCategories));

    private void IterateCategoryTreeCore(List<ImportCategory>? importCategories, List<ImportCategory>? allImportCategories, List<IContent> allUmbracoCategories, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, IContent? parentContent, int syncUser, bool delete, ImportSyncProgressTracker? progress, ImportContentSnapshot snapshot, List<IContent>? categoriesAwaitingDelete = null)
    {

        if (parentContent == null || importCategories == null || allImportCategories == null)
        {
            return;
        }

        if (delete)
        {
            // Delete Categories

            // Create a HashSet of identifiers from importCategory for efficient lookups
            var importCategoryIdentifiers = new HashSet<string>(importCategories.Select(x => x.Identifier));

            // Delete Category not present in the importCategoryIdentifiers
            for (int i = allUmbracoCategories.Count - 1; i >= 0; i--)
            {
                var umbracoCategory = allUmbracoCategories[i];
                if (snapshot.IsDeleted(umbracoCategory.Id))
                    continue;
                var isSyncDisabled = umbracoCategory.HasProperty("ekmDisableSync") && umbracoCategory.GetValue<bool>("ekmDisableSync");

                if (umbracoCategory.ParentId != parentContent.Id)
                {
                    continue;
                }

                if (isSyncDisabled)
                {
                    continue;
                }


                var categoryIdentifier = umbracoCategory.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";

                // Check if the category exists in the imported categories
                var importCategory = allImportCategories.FirstOrDefault(x => x.Identifier == categoryIdentifier);

                if (importCategory == null && categoriesAwaitingDelete != null)
                {
                    // The caller deletes it once products have been moved out of it.
                    if (!categoriesAwaitingDelete.Contains(umbracoCategory))
                        categoriesAwaitingDelete.Add(umbracoCategory);
                    continue;
                }

                if (importCategory == null)
                {
                    // Category not found in import, so it should be deleted
                    _logger.LogInformation($"Delete category Id: {umbracoCategory.Id} Name: {umbracoCategory.Name} Identifier: {categoryIdentifier}");

                    DeleteContent(umbracoCategory, syncUser);
                    snapshot.DeletedSubtree(umbracoCategory.Id);
                    categoriesDeleted++;
                }

            }

        }

        snapshot.CompactDeleted();

        foreach (var importCategory in importCategories)
        {
            var content = GetOrCreateContent(categoryContentType, allUmbracoCategories, importCategory.NodeName, importCategory.Identifier, parentContent, syncUser, out bool create);

            if (content == null)
            {
                LogSyncProgress(progress);
                continue;
            }

            if (create)
            {
                allUmbracoCategories.Add(content);
                snapshot.Include(content);
            }

            var newParent = string.IsNullOrEmpty(importCategory.ParentIdentifier) ? umbracoRootContent : allUmbracoCategories.FirstOrDefault(x => x.GetValue<string>(Configuration.ImportAliasIdentifier) == importCategory.ParentIdentifier);

            if (newParent != null && newParent.Id != content.ParentId)
            {
                _logger.LogInformation($"Category moved. Id: {content.Id} Name: {content.Name} Old Parent: {content.ParentId} New Parent: {newParent.Id} ParentIdentifier: {importCategory.ParentIdentifier}");

                var oldParentId = content.ParentId;
                MoveContent(content, newParent.Id, syncUser);
                snapshot.Moved(content, oldParentId);
                snapshot.RefreshDescendants(_contentService, content.Id);
            }

            var save = create;

            SaveCategory(content, importCategory, allUmbracoMedia, mediaIndex, create, syncUser);
            snapshot.Added(content);

            LogSyncProgress(progress);

            IterateCategoryTreeCore(importCategory.SubCategories, allImportCategories, allUmbracoCategories, allUmbracoMedia, mediaIndex, content, syncUser, delete, progress, snapshot, categoriesAwaitingDelete);
        }
    }

    private sealed record PendingCategoryDelete(IContent Category, HashSet<int> SubtreeIds, bool HoldsFeedCategory);

    /// <summary>
    /// Takes the categories that are about to be deleted, and the categories under them, out of the list the
    /// product step resolves categories from. A product must never be saved or moved into one of them.
    /// </summary>
    private static List<PendingCategoryDelete> HideCategoriesAwaitingDelete(List<IContent> categoriesAwaitingDelete, List<IContent> allUmbracoCategories, List<ImportCategory>? allImportCategories)
    {
        var pending = new List<PendingCategoryDelete>(categoriesAwaitingDelete.Count);
        if (categoriesAwaitingDelete.Count == 0)
            return pending;

        var feedIdentifiers = (allImportCategories ?? new List<ImportCategory>()).Select(x => x.Identifier).ToHashSet();
        var childrenByParentId = BuildChildrenByParentId(allUmbracoCategories);
        var hidden = new HashSet<int>();

        foreach (var category in categoriesAwaitingDelete)
        {
            var subtreeIds = new HashSet<int> { category.Id };
            var holdsFeedCategory = false;
            hidden.Add(category.Id);
            var queue = new Queue<int>();
            queue.Enqueue(category.Id);

            while (queue.TryDequeue(out var parentId))
            {
                if (!childrenByParentId.TryGetValue(parentId, out var children))
                    continue;

                foreach (var child in children)
                {
                    if (!subtreeIds.Add(child.Id))
                        continue;

                    // A category that is in the feed stays available to the product step.
                    if (feedIdentifiers.Contains(child.GetValue<string>(Configuration.ImportAliasIdentifier) ?? ""))
                        holdsFeedCategory = true;
                    else
                        hidden.Add(child.Id);

                    queue.Enqueue(child.Id);
                }
            }

            pending.Add(new PendingCategoryDelete(category, subtreeIds, holdsFeedCategory));
        }

        allUmbracoCategories.RemoveAll(x => hidden.Contains(x.Id));

        return pending;
    }

    /// <summary>
    /// Deletes the categories that are missing from the feed. Runs after the product step, so a product that the
    /// feed lists under another category has already been moved there and keeps its key.
    /// </summary>
    private void DeleteCategoriesAwaitingDelete(List<PendingCategoryDelete> pending, List<ImportProduct>? importProducts, List<IContent> allUmbracoProducts, List<IContent> allUmbracoCategories, int syncUser)
    {
        if (pending.Count == 0)
            return;

        var categoriesByIdentifier = BuildContentByIdentifier(allUmbracoCategories);
        var importProductsByIdentifier = new Dictionary<string, ImportProduct>();
        foreach (var importProduct in importProducts ?? new List<ImportProduct>())
            importProductsByIdentifier.TryAdd(importProduct.Identifier, importProduct);

        foreach (var entry in pending)
        {
            var category = entry.Category;
            var categoryIdentifier = category.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";

            if (entry.HoldsFeedCategory)
            {
                // The feed still lists a category under this one, and deleting would delete that category too.
                _logger.LogWarning("Category {Id} {Name} ({Identifier}) is not in the import but was not deleted, because a category from the import is still under it.", category.Id, category.Name, categoryIdentifier);
                continue;
            }

            // A product that is in the feed can still be here when it keeps its primary category
            // (PreservePrimaryCategory). Its category is going away, so move it to the feed's first category.
            foreach (var product in allUmbracoProducts.Where(x => entry.SubtreeIds.Contains(x.ParentId)).ToList())
            {
                var productIdentifier = product.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";
                if (!importProductsByIdentifier.TryGetValue(productIdentifier, out var importProduct))
                    continue;

                var targetIdentifier = importProduct.Categories?.FirstOrDefault();
                if (string.IsNullOrWhiteSpace(targetIdentifier) || !categoriesByIdentifier.TryGetValue(targetIdentifier, out var target))
                {
                    _logger.LogWarning("Product {Id} {Name} ({Identifier}) is deleted with category {CategoryId}, because its import category {TargetIdentifier} does not exist.", product.Id, product.Name, productIdentifier, category.Id, targetIdentifier);
                    continue;
                }

                _logger.LogInformation("Product {Id} {Name} ({Identifier}) moved to category {TargetId} before category {CategoryId} is deleted.", product.Id, product.Name, productIdentifier, target.Id, category.Id);
                MoveContent(product, target.Id, syncUser);
            }

            _logger.LogInformation($"Delete category Id: {category.Id} Name: {category.Name} Identifier: {categoryIdentifier}");

            DeleteContent(category, syncUser);
            categoriesDeleted++;
        }
    }

    private void IterateProductTree(List<ImportProduct> importProducts, List<IContent> allEkomNodes, List<IContent> allUmbracoProducts, List<IContent> allUmbracoCategories, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, int syncUser, bool delete = true, IContent? recycleBinNode = null, IContent? productProcessNode = null, bool forceUpdate = false, ImportSyncProgressTracker? progress = null)
    {
        ArgumentNullException.ThrowIfNull(categoryContentType);
        ArgumentNullException.ThrowIfNull(productContentType);
        ArgumentNullException.ThrowIfNull(umbracoRootContent);
        ArgumentNullException.ThrowIfNull(catalogContentType);

        _logger.LogInformation($"Iterating products. Import Count: {(importProducts != null ? importProducts.Count : 0)} Umbraco Product Count: {allUmbracoProducts.Count} Umbraco Categories Count: {allUmbracoCategories.Count} Delete: {delete}");

        if (importProducts != null && importProducts.Count > 0)
        {
            var umbracoCategoriesById = allUmbracoCategories.ToDictionary(x => x.Id);
            var umbracoCategoriesByIdentifier = BuildContentByIdentifier(allUmbracoCategories);
            var umbracoProductsByIdentifier = BuildContentByIdentifier(allUmbracoProducts);
            var umbracoProductsByParentId = BuildChildrenByParentId(allUmbracoProducts);
            var ekomNodesByParentId = BuildChildrenByParentId(allEkomNodes);
            var snapshot = new ImportContentSnapshot(allEkomNodes, ekomNodesByParentId);
            snapshot.Register(allUmbracoProducts);
            snapshot.Register(allUmbracoCategories);
            var movedProducts = new HashSet<int>();

            // Validate the original feed before handlers can exclude products.
            if (delete && importProducts.Sum(x => x.Categories.Count) <= 0)
                throw new ArgumentException("No products connected to categories in importProducts, sync stopped");

            var eligibleProducts = new List<ImportProduct>(importProducts.Count);
            foreach (var importProduct in importProducts)
            {
                umbracoProductsByIdentifier.TryGetValue(importProduct.Identifier, out var existingProduct);
                if (!IsProductExcludedFromImport(importProduct, existingProduct))
                {
                    eligibleProducts.Add(importProduct);
                }
                else
                {
                    LogSyncProgress(progress);
                }
            }

            if (delete)
            {
                var deletedProducts = false;
                var importProductIdentifiers = eligibleProducts.Select(x => x.Identifier).ToHashSet();

                var importProductsById = new Dictionary<string, ImportProduct>();

                foreach (var product in eligibleProducts)
                {
                    if (!importProductsById.TryAdd(product.Identifier, product))
                    {
                        _logger.LogWarning("Duplicate identifier '{Identifier}' found in importProducts, skipping duplicate", product.Identifier);
                    }
                }

                for (int i = allUmbracoProducts.Count - 1; i >= 0; i--)
                {
                    var umbracoProduct = allUmbracoProducts[i];
                    if (snapshot.IsDeleted(umbracoProduct.Id))
                        continue;
                    if (umbracoProduct.HasProperty("ekmDisableSync") && umbracoProduct.GetValue<bool>("ekmDisableSync"))
                        continue;

                    var productIdentifier = umbracoProduct.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";

                    // Not in import? Delete.
                    if (!importProductIdentifiers.Contains(productIdentifier))
                    {
                        if (recycleBinNode != null && recycleBinNode.Id == umbracoProduct.ParentId)
                        {
                            continue;
                        }

                        _logger.LogInformation($"Product deleted Id: {umbracoProduct.Id} Name: {umbracoProduct.Name} Parent: {umbracoProduct.ParentId} ProductIdentifier: {productIdentifier}");

                        if (recycleBinNode != null)
                        {
                            UnpublishForRecycle(umbracoProduct, syncUser);
                            var oldParentId = umbracoProduct.ParentId;
                            MoveContent(umbracoProduct, recycleBinNode.Id, syncUser);
                            MoveIndexedContent(umbracoProductsByParentId, umbracoProduct, oldParentId, recycleBinNode.Id);
                            snapshot.Moved(umbracoProduct, oldParentId);
                        }
                        else
                        {
                            DeleteContent(umbracoProduct, syncUser);
                            snapshot.DeletedSubtree(umbracoProduct.Id);
                            deletedProducts = true;
                        }
     
                        productDeleted++;
                        continue;
                    }

                    // Check if product moved (also handles restore from recycle bin)
                    if (importProductsById.TryGetValue(productIdentifier, out var importProduct))
                    {
                        var newCategoryIdentifier = importProduct.Categories?.FirstOrDefault();

                        if (string.IsNullOrWhiteSpace(newCategoryIdentifier))
                            continue;

                        var isInRecycleBin = recycleBinNode != null && umbracoProduct.ParentId == recycleBinNode.Id;

                        if (importProduct.PreservePrimaryCategory && !isInRecycleBin)
                            continue;

                        // Only read current category identifier if parent is actually a category (not recycle bin)
                        var currentCategoryIdentifier = "";
                        if (!isInRecycleBin && umbracoCategoriesById.TryGetValue(umbracoProduct.ParentId, out var parentCategory))
                        {
                            currentCategoryIdentifier = parentCategory.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";
                        }

                        // If in recycle bin, always allow "move" (restore). Otherwise only when identifier changed.
                        var needsMove = isInRecycleBin || newCategoryIdentifier != currentCategoryIdentifier;
                        if (!needsMove)
                            continue;

                        if (umbracoCategoriesByIdentifier.TryGetValue(newCategoryIdentifier, out var newCategory))
                        {
                            var oldParentId = umbracoProduct.ParentId;

                            _logger.LogInformation(
                                $"Product {(isInRecycleBin ? "restored" : "moved")}. " +
                                $"Id: {umbracoProduct.Id} Name: {umbracoProduct.Name} Parent: {umbracoProduct.ParentId} " +
                                $"ProductIdentifier: {productIdentifier} Current Parent Category Identifier: {currentCategoryIdentifier} " +
                                $"New Parent Category Identifier: {newCategoryIdentifier}");

                            MoveContent(umbracoProduct, newCategory.Id, syncUser);
                            MoveIndexedContent(umbracoProductsByParentId, umbracoProduct, oldParentId, newCategory.Id);
                            snapshot.Moved(umbracoProduct, oldParentId);
                            movedProducts.Add(umbracoProduct.Id);

                            if (isInRecycleBin)
                                _contentService.SaveAndPublish(umbracoProduct, userId: syncUser);
                        }
                        else
                        {
                            if (recycleBinNode != null)
                            {
                                _logger.LogInformation(
                                    $"Product deleted and moved to recycle bin. Product moved, category does not exist yet. " +
                                    $"Id: {umbracoProduct.Id} Name: {umbracoProduct.Name} Parent: {umbracoProduct.ParentId} " +
                                    $"ProductIdentifier: {productIdentifier} Current Parent Category Identifier: {currentCategoryIdentifier} " +
                                    $"New Parent Category Identifier: {newCategoryIdentifier}");

                                UnpublishForRecycle(umbracoProduct, syncUser);
                                var oldParentId = umbracoProduct.ParentId;
                                MoveContent(umbracoProduct, recycleBinNode.Id, syncUser);
                                MoveIndexedContent(umbracoProductsByParentId, umbracoProduct, oldParentId, recycleBinNode.Id);
                                snapshot.Moved(umbracoProduct, oldParentId);
                                movedProducts.Add(umbracoProduct.Id);
                            }
                            else
                            {
                                _logger.LogInformation(
                                    $"Product deleted. Product moved, category does not exist yet. " +
                                    $"Id: {umbracoProduct.Id} Name: {umbracoProduct.Name} Parent: {umbracoProduct.ParentId} " +
                                    $"ProductIdentifier: {productIdentifier} Current Parent Category Identifier: {currentCategoryIdentifier} " +
                                    $"New Parent Category Identifier: {newCategoryIdentifier}");

                                DeleteContent(umbracoProduct, syncUser);
                                snapshot.DeletedSubtree(umbracoProduct.Id);
                                deletedProducts = true;
                            }

                            productDeleted++;
                        }
                    }

                }
                if (deletedProducts)
                {
                    snapshot.CompactDeleted();
                    // Rebuild only after actual deletion, never once per moved product.
                    umbracoProductsByIdentifier = BuildContentByIdentifier(allUmbracoProducts);
                    umbracoProductsByParentId = BuildChildrenByParentId(allUmbracoProducts);
                    umbracoCategoriesById = allUmbracoCategories.ToDictionary(x => x.Id);
                    umbracoCategoriesByIdentifier = BuildContentByIdentifier(allUmbracoCategories);
                }
            }

            _logger.LogInformation($"Iterating {eligibleProducts.Count} products");

            var refreshPrices = Configuration.Instance.UseDatabasePrices;
            for (var productIndex = 0; productIndex < eligibleProducts.Count; productIndex++)
            {
                var importProduct = eligibleProducts[productIndex];
                if (refreshPrices && productIndex % PriceRefreshChunkSize == 0)
                {
                    RefreshChunkPrices(eligibleProducts, productIndex, umbracoProductsByIdentifier, ekomNodesByParentId);
                }

                if (importProduct.Categories.Count > 0)
                {
                    IContent? primaryCategoryContent = null;

                    foreach (var categoryIdentifier in importProduct.Categories)
                    {
                        if (umbracoCategoriesByIdentifier.TryGetValue(categoryIdentifier, out var primaryCategory))
                        {
                            primaryCategoryContent = primaryCategory;
                            break;
                        }

                    }

                    if (primaryCategoryContent != null)
                    {
                        var umbracoChildrenContent = GetIndexedChildren(umbracoProductsByParentId, primaryCategoryContent.Id);

                        var create = false;
                        IContent? productContent;
                        if (importProduct.PreservePrimaryCategory
                            && umbracoProductsByIdentifier.TryGetValue(importProduct.Identifier, out var existingProduct))
                        {
                            productContent = existingProduct;
                        }
                        else
                        {
                            productContent = GetOrCreateContent(productContentType, umbracoChildrenContent, importProduct.NodeName, importProduct.Identifier, primaryCategoryContent, syncUser, out create);
                        }

                        if (productContent == null)
                        {
                            LogSyncProgress(progress);
                            continue;
                        }

                        if (create)
                        {
                            allUmbracoProducts.Add(productContent);
                            umbracoChildrenContent.Add(productContent);
                            umbracoProductsByIdentifier.TryAdd(importProduct.Identifier, productContent);
                            allEkomNodes.Add(productContent);
                            GetIndexedChildren(ekomNodesByParentId, primaryCategoryContent.Id).Add(productContent);
                            snapshot.Added(productContent);
                        }

                        var save = create;

                        var parentBeforeSave = productContent.ParentId;
                        SaveProduct(productContent, importProduct, allUmbracoCategories, allUmbracoMedia, mediaIndex, create, syncUser, recycleBinNode, productProcessNode, forceUpdate);
                        if (importProduct.Exception is ImportTreeOperationException)
                            throw new InvalidOperationException($"Product {productContent.Id} could not complete its required tree operation.", importProduct.Exception);

                        if (parentBeforeSave != productContent.ParentId)
                        {
                            MoveIndexedContent(umbracoProductsByParentId, productContent, parentBeforeSave, productContent.ParentId);
                            snapshot.Moved(productContent, parentBeforeSave);
                            movedProducts.Add(productContent.Id);
                        }
                        snapshot.Added(productContent);
                        if (movedProducts.Remove(productContent.Id))
                            snapshot.RefreshDescendants(_contentService, productContent.Id);

                        IterateVariantGroupsCore(importProduct.VariantGroups, productContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser, snapshot, forceUpdate, recycleBinNode, productProcessNode);
                    }
                    else
                    {
                        _logger.LogWarning($"Failed to save product {importProduct.SKU}, no primary category found. '{string.Join(",", importProduct.Categories)}'");
                    }
                }
                else
                {
                    _logger.LogWarning($"Failed to save product {importProduct.SKU}, no categories found.");
                }

                LogSyncProgress(progress);
            }
            _freshPriceKeys.Clear();
            snapshot.CompactDeleted();
        }

    }

    private bool IsProductExcludedFromImport(ImportProduct importProduct, IContent? productContent)
    {
        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var args = new ImportProductEvaluatingEventArgs(importProduct, productContent, umbracoRootContent.Key);
        OnProductImportEvaluating(this, args).GetAwaiter().GetResult();
        return args.ExcludeFromImport;
    }

    private void LogSyncProgress(ImportSyncProgressTracker? progress)
    {
        if (progress == null)
        {
            return;
        }

        var percentage = progress.ProcessItem();
        if (!percentage.HasValue)
        {
            return;
        }

        _logger.LogInformation(
            "Import sync progress: {Progress}% ({ProcessedItems}/{TotalItems} categories and products processed).",
            percentage.Value,
            progress.ProcessedItems,
            progress.TotalItems);
    }

    private void IterateVariantGroups(List<ImportVariantGroup> importVariantGroups, IContent productContent, List<IContent> allEkomNodes, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, int syncUser, Dictionary<int, List<IContent>>? ekomNodesByParentId = null, bool forceUpdate = false, IContent? recycleBinNode = null, IContent? productProcessNode = null)
    {
        var snapshot = new ImportContentSnapshot(allEkomNodes, ekomNodesByParentId);
        IterateVariantGroupsCore(importVariantGroups, productContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser, snapshot, forceUpdate, recycleBinNode, productProcessNode);
        snapshot.CompactDeleted();
    }

    private void IterateVariantGroupsCore(List<ImportVariantGroup> importVariantGroups, IContent productContent, List<IContent> allEkomNodes, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, int syncUser, ImportContentSnapshot snapshot, bool forceUpdate, IContent? recycleBinNode, IContent? productProcessNode)
    {
        var ekomNodesByParentId = snapshot.Children;
        var umbracoVariantGroupChildrenContent = GetIndexedChildren(ekomNodesByParentId, productContent.Id);

        // Delete Variant Groups

        // Create a HashSet of identifiers from importVariantGroup for efficient lookups
        var importVariantGroupsIdentifiers = new HashSet<string>(importVariantGroups.Select(x => x.Identifier));

        // Delete VariantGroup not present
        for (int i = umbracoVariantGroupChildrenContent.Count - 1; i >= 0; i--)
        {
            var umbracoVariantGroup = umbracoVariantGroupChildrenContent[i];
            if (snapshot.IsDeleted(umbracoVariantGroup.Id))
                continue;

            var variantGroupIdentifier = umbracoVariantGroup.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";
            if (!importVariantGroupsIdentifiers.Contains(variantGroupIdentifier))
            {
                _logger.LogInformation($"Delete variant Group Id: {umbracoVariantGroup.Id} Name: {umbracoVariantGroup.Name} Identifier: {variantGroupIdentifier} Product Id: {productContent.Id} Product SKU: {productContent.GetValue<string>("sku")}");

                DeleteContent(umbracoVariantGroup, -1);
                snapshot.DeletedSubtree(umbracoVariantGroup.Id);
                variantGroupDeleted++;
            }

        }

        snapshot.CompactChildren();

        foreach (var importVariantGroup in importVariantGroups)
        {
            var variantGroupContent = GetOrCreateContent(productVariantGroupContentType, umbracoVariantGroupChildrenContent, importVariantGroup.NodeName, importVariantGroup.Identifier, productContent, syncUser, out bool create);

            if (variantGroupContent == null)
            {
                continue;
            }

            var save = create;

            if (create)
            {
                allEkomNodes.Add(variantGroupContent);
                umbracoVariantGroupChildrenContent.Add(variantGroupContent);
                snapshot.Added(variantGroupContent);
            }

            SaveVariantGroup(variantGroupContent, importVariantGroup, allUmbracoMedia, mediaIndex, create, syncUser, productContent, forceUpdate: forceUpdate, recycleBinNode: recycleBinNode, productProcessNode: productProcessNode);
            snapshot.Added(variantGroupContent);

            IterateVariantsCore(importVariantGroup.Variants, variantGroupContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser, true, snapshot, forceUpdate, recycleBinNode, productProcessNode, productContent);
        }
    }

    private void IterateVariants(List<ImportVariant> importVariants, IContent variantGroupContent, List<IContent> allEkomNodes, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, int syncUser, bool delete = true, Dictionary<int, List<IContent>>? ekomNodesByParentId = null, bool forceUpdate = false, IContent? recycleBinNode = null, IContent? productProcessNode = null, IContent? productContent = null)
    {
        var snapshot = new ImportContentSnapshot(allEkomNodes, ekomNodesByParentId);
        IterateVariantsCore(importVariants, variantGroupContent, allEkomNodes, allUmbracoMedia, mediaIndex, syncUser, delete, snapshot, forceUpdate, recycleBinNode, productProcessNode, productContent);
        snapshot.CompactDeleted();
    }

    private void IterateVariantsCore(List<ImportVariant> importVariants, IContent variantGroupContent, List<IContent> allEkomNodes, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, int syncUser, bool delete, ImportContentSnapshot snapshot, bool forceUpdate, IContent? recycleBinNode, IContent? productProcessNode, IContent? productContent)
    {
        if (variantGroupContent == null || variantGroupContent.Id == 0)
        {
            _logger.LogError("Could not iterate variants. Variant Groups null or id 0. Name: {Name} Id: {Id} Path: {Path}", variantGroupContent?.Name ?? "", variantGroupContent?.Id, variantGroupContent?.Path ?? "");
            return;
        }

        var ekomNodesByParentId = snapshot.Children;
        var umbracoVariantsChildrenContent = GetIndexedChildren(ekomNodesByParentId, variantGroupContent.Id);

        if (delete)
        {
            // Delete Variants

            // Create a HashSet of identifiers from importVariantGroup for efficient lookups
            var importVariantsIdentifiers = new HashSet<string>(importVariants.Select(x => x.Identifier));

            // Delete VariantGroup not present
            for (int i = umbracoVariantsChildrenContent.Count - 1; i >= 0; i--)
            {
                var umbracoVariant = umbracoVariantsChildrenContent[i];
                if (snapshot.IsDeleted(umbracoVariant.Id))
                    continue;

                var variantIdentifier = umbracoVariant.GetValue<string>(Configuration.ImportAliasIdentifier) ?? "";
                if (!importVariantsIdentifiers.Contains(variantIdentifier))
                {
                    _logger.LogInformation($"Delete variant Id: {umbracoVariant.Id} Name: {umbracoVariant.Name} Identifier: {variantIdentifier}");

                    DeleteContent(umbracoVariant, -1);
                    snapshot.DeletedSubtree(umbracoVariant.Id);
                    variantDeleted++;
                }

            }
        }


        snapshot.CompactChildren();

        foreach (var importVariant in importVariants)
        {
            var variantContent = GetOrCreateContent(productVariantContentType, umbracoVariantsChildrenContent, importVariant.NodeName, importVariant.Identifier, variantGroupContent, syncUser, out bool create);

            if (variantContent == null)
            {
                continue;
            }

            var save = create;

            if (create)
            {
                allEkomNodes.Add(variantContent);
                umbracoVariantsChildrenContent.Add(variantContent);
                snapshot.Added(variantContent);
            }

            SaveVariant(variantContent, importVariant, allUmbracoMedia, mediaIndex, create, syncUser, forceUpdate: forceUpdate, recycleBinNode: recycleBinNode, productProcessNode: productProcessNode, productContent: productContent);
            snapshot.Added(variantContent);
        }
    }

    private void SaveCategory(IContent categoryContent, ImportCategory importCategory, List<IMedia>? allUmbracoMedia, ImportMediaIndex? mediaIndex, bool create, int syncUser)
    {
        try
        {
            var args = new ImportCategoryEventArgs(categoryContent, importCategory, create, false, false);

            OnCategorySaveStarting(this, args).GetAwaiter().GetResult();

            var saveImages = args.ImagesHaveNoChanges ? false : ImportMedia(categoryContent, importCategory.Images, allUmbracoMedia, mediaIndex, preserveExistingValues: importCategory.PreserveExistingValues);

            var compareValue = importCategory.Comparer ?? ComputeSha256Hash(importCategory, new string[] { "SubCategories", "Images", "Products", "EventProperties" });

            // If no changes are found and not creating then return,
            if (!HasContentChanges(ImportComparer.Get(categoryContent), compareValue) && !args.IsCreateOperation && !saveImages)
            {
                return;
            }

            categoryContent.SetProperty("title", importCategory.Title);

            if (importCategory.Slug != null && importCategory.Slug.Any())
            {
                categoryContent.SetSlug(importCategory.Slug);
            }

            if (!string.IsNullOrEmpty(importCategory.SKU))
            {
                categoryContent.SetValue("sku", importCategory.SKU);
            }

            categoryContent.SetProperty("description", importCategory.Description);

            categoryContent.SetValue(Configuration.ImportAliasIdentifier, importCategory.Identifier);

            if (importCategory.AdditionalProperties != null && importCategory.AdditionalProperties.Any())
            {
                foreach (var property in importCategory.AdditionalProperties)
                {
                    if (categoryContent.HasProperty(property.Key))
                        categoryContent.SetAdditionalProperty(property.Key, property.Value);
                }
            }

            if (importCategory.SortOrder.HasValue)
            {
                categoryContent.SortOrder = importCategory.SortOrder.Value;
            }
            
            ImportComparer.Set(categoryContent, compareValue);

            categoryContent.Name = importCategory.NodeName;

            if (importCategory.TemplateId.HasValue)
            {
                categoryContent.TemplateId = importCategory.TemplateId.Value;
            }

            SaveEvent(categoryContent, importCategory, importCategory.SaveEvent, importCategory.PreservePublishStatus, syncUser, args.IsCreateOperation);

            categoriesSaved.Add(importCategory);

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to save Category: {importCategory.Identifier} Message: {ex.Message}");
            throw;
        }

    }
    private void SaveProduct(IContent productContent, ImportProduct importProduct, List<IContent>? allUmbracoCategories, List<IMedia>? allUmbracoMedia, ImportMediaIndex? mediaIndex, bool create, int syncUser, IContent? recycleBinNode = null, IContent? productProcessNode = null, bool forceUpdate = false)
    {
        try
        {
            var args = new ImportProductEventArgs(productContent, importProduct, create, false, false);

            OnProductSaveStarting(this, args).GetAwaiter().GetResult();

            var databasePrices = Configuration.Instance.UseDatabasePrices;
            if (databasePrices)
            {
                if (args.IsCreateOperation && productContent.Key == Guid.Empty) productContent.Key = Guid.NewGuid();
                SaveDatabasePrices(productContent, importProduct.Price);
            }

            var perStoreStock = Configuration.Instance.PerStoreStock;

            // Always do stock update
            if (importProduct.Stock.Any())
            {
                foreach (var stock in importProduct.Stock)
                {
                    var currentStock = perStoreStock ? _stock.GetStock(productContent.Key, stock.StoreAlias) : _stock.GetStock(productContent.Key);
                    var newStock = stock.Stock >= 0 ? stock.Stock : 0;

                    if (newStock != currentStock)
                    {
                        QueueStock(productContent.Key, perStoreStock ? stock.StoreAlias : null, newStock);
                    }
                }
            }

            SaveWarehouseStock(importProduct.SKU, importProduct.WarehouseStock);

            var saveImages = false;
            var saveFiles = false;

            if (allUmbracoMedia is not null)
            {
                if (!args.ImagesHaveNoChanges)
                {
                    saveImages = ImportMedia(productContent, importProduct.Images, allUmbracoMedia, mediaIndex, preserveExistingValues: importProduct.PreserveExistingValues);
                }

                if (!args.FilesHaveNoChanges)
                {
                    saveFiles = ImportMedia(productContent, importProduct.Files, allUmbracoMedia, mediaIndex, ImportMediaTypes.File, ImportMediaContentTypes.files, preserveExistingValues: importProduct.PreserveExistingValues);
                }
            }

            var compareValue = importProduct.Comparer ?? ComputeSha256Hash(importProduct, databasePrices
                ? new string[] { "VariantGroups", "Images", "EventProperties", "Files", "Stock", "WarehouseStock", "UpdateSlug", "Price" }
                : new string[] { "VariantGroups", "Images", "EventProperties", "Files", "Stock", "WarehouseStock", "UpdateSlug" });

            // If no changes are found and not creating then return,
            if (!forceUpdate && !HasContentChanges(ImportComparer.Get(productContent), compareValue) && !args.IsCreateOperation && !saveImages && !saveFiles)
            {
                return;
            }

            if (!importProduct.PreserveExistingValues || create)
            {
                productContent.SetProperty("title", importProduct.Title);
            }

            if (importProduct.Slug != null && importProduct.Slug.Any())
            {
                productContent.SetSlug(importProduct.Slug);
            }
            if (!string.IsNullOrEmpty(importProduct.SKU))
            {
                productContent.SetValue("sku", importProduct.SKU);
            }

            if (!importProduct.PreserveExistingValues)
            {
                if (productContent.HasProperty("summary"))
                {
                    productContent.SetProperty("summary", importProduct.Summary);
                }
                productContent.SetProperty("description", importProduct.Description);
            }

            productContent.SetValue(Configuration.ImportAliasIdentifier, importProduct.Identifier);

            if (!databasePrices && importProduct.Price.Any())
            {
                foreach (var price in importProduct.Price)
                {
                    productContent.SetPrice(price.StoreAlias, price.Currency, price.Price);
                }
            }

            if (importProduct.Vat.HasValue)
            {
                productContent.SetValue("vat", importProduct.Vat);
            }

            if (importProduct.SortOrder.HasValue)
            {
                productContent.SortOrder = importProduct.SortOrder.Value;
            }

            if (importProduct.AdditionalProperties != null && importProduct.AdditionalProperties.Any())
            {
                foreach (var property in importProduct.AdditionalProperties)
                {
                    if (productContent.HasProperty(property.Key))
                    {
                        productContent.SetAdditionalProperty(property.Key, property.Value);
                    }
                }
            }

            if (!importProduct.PreserveExistingValues || create)
            {
                if (importProduct.Categories.Count > 1 && allUmbracoCategories != null)
                {
                    var categoryIdentifiers = new HashSet<string>(importProduct.Categories.Skip(1));

                    var umbracoCategories = allUmbracoCategories
                        .Where(x => categoryIdentifiers.Contains(x.GetValue<string>(Configuration.ImportAliasIdentifier) ?? ""))
                        .ToList();

                    var udis = umbracoCategories.Select(x => x.GetUdi());

                    var stringUdis = string.Join(",", udis.Select(x => x.ToString()));

                    productContent.SetValue("categories", stringUdis);
                }
                else
                {
                    productContent.SetValue("categories", "");
                }
            }

            if (importProduct.EnableBackorder.HasValue)
            {
                productContent.SetValue("enableBackorder", importProduct.EnableBackorder.Value);
            }

            ImportComparer.Set(productContent, compareValue);

            productContent.Name = importProduct.NodeName;

            if (importProduct.TemplateId.HasValue)
            {
                productContent.TemplateId = importProduct.TemplateId.Value;
            }

            SaveEvent(productContent, importProduct, importProduct.SaveEvent, importProduct.PreservePublishStatus, syncUser, args.IsCreateOperation, recycleBinNode, productProcessNode);

            productsSaved.Add(importProduct);

        }
        catch (Exception ex)
        {
            _logger.LogError(ex, $"Failed to save Product: Sku: {importProduct.SKU} Message: {ex.Message}");
            importProduct.Exception = ex;
            productsSaved.Add(importProduct);
        }
    }
    private void SaveVariantGroup(IContent variantGroupContent, ImportVariantGroup importVariantGroup, List<IMedia> allUmbracoMedia, ImportMediaIndex mediaIndex, bool create, int syncUser, IContent productContent, bool forceUpdate = false, IContent? recycleBinNode = null, IContent? productProcessNode = null)
    {
        var saveImages = ImportMedia(variantGroupContent, importVariantGroup.Images, allUmbracoMedia, mediaIndex, preserveExistingValues: importVariantGroup.PreserveExistingValues);

        var compareValue = importVariantGroup.Comparer ?? ComputeSha256Hash(importVariantGroup, new string[] { "Variants", "Images", "EventProperties" });

        // If no changes are found and not creating then return,
        if (!forceUpdate && !HasContentChanges(ImportComparer.Get(variantGroupContent), compareValue) && !create && !saveImages)
        {
            return;
        }

        variantGroupContent.SetProperty("title", importVariantGroup.Title);

        variantGroupContent.SetValue(Configuration.ImportAliasIdentifier, importVariantGroup.Identifier);

        if (importVariantGroup.AdditionalProperties != null && importVariantGroup.AdditionalProperties.Any())
        {
            foreach (var property in importVariantGroup.AdditionalProperties)
            {
                variantGroupContent.SetAdditionalProperty(property.Key, property.Value);
            }
        }

        if (importVariantGroup.SortOrder.HasValue)
        {
            variantGroupContent.SortOrder = importVariantGroup.SortOrder.Value;
        }

        ImportComparer.Set(variantGroupContent, compareValue);

        variantGroupContent.Name = importVariantGroup.NodeName;

        SaveEvent(variantGroupContent, importVariantGroup, importVariantGroup.SaveEvent, importVariantGroup.PreservePublishStatus, syncUser, create, recycleBinNode, productProcessNode, productContent);

        variantGroupsSaved.Add(importVariantGroup);
    }
    private void SaveVariant(IContent variantContent, ImportVariant importVariant, List<IMedia>? allUmbracoMedia, ImportMediaIndex? mediaIndex, bool create, int syncUser, bool forceUpdate = false, IContent? recycleBinNode = null, IContent? productProcessNode = null, IContent? productContent = null)
    {
        var args = new ImportVariantEventArgs(variantContent, importVariant, create, false, false);

        OnVariantSaveStarting(this, args).GetAwaiter().GetResult();

        var databasePrices = Configuration.Instance.UseDatabasePrices;
        if (databasePrices)
        {
            if (args.IsCreateOperation && variantContent.Key == Guid.Empty) variantContent.Key = Guid.NewGuid();
            SaveDatabasePrices(variantContent, importVariant.Price);
        }

        var perStoreStock = Configuration.Instance.PerStoreStock;

        // Always do stock update
        if (importVariant.Stock.Any())
        {
            foreach (var stock in importVariant.Stock)
            {
                var currentStock = perStoreStock ? _stock.GetStock(variantContent.Key, stock.StoreAlias) : _stock.GetStock(variantContent.Key);
                var newStock = stock.Stock >= 0 ? stock.Stock : 0;

                // Only update if we find change 
                if (newStock != currentStock)
                    {
                        QueueStock(variantContent.Key, perStoreStock ? stock.StoreAlias : null, newStock);
                    }
            }
        }

        SaveWarehouseStock(importVariant.SKU, importVariant.WarehouseStock);

        var saveImages = false;
        var saveFiles = false;

        if (allUmbracoMedia != null)
        {
            saveImages = args.ImagesHaveNoChanges ? false : ImportMedia(variantContent, importVariant.Images, allUmbracoMedia, mediaIndex, preserveExistingValues: importVariant.PreserveExistingValues);

            saveFiles = args.FilesHaveNoChanges ? false : ImportMedia(variantContent, importVariant.Files, allUmbracoMedia, mediaIndex, ImportMediaTypes.File, ImportMediaContentTypes.files, preserveExistingValues: importVariant.PreserveExistingValues);
        }

        var compareValue = importVariant.Comparer ?? ComputeSha256Hash(importVariant, databasePrices
            ? new string[] { "Images", "EventProperties", "Files", "Stock", "WarehouseStock", "Price" }
            : new string[] { "Images", "EventProperties", "Files", "Stock", "WarehouseStock" });

        // If no changes are found and not creating then return,
        if (!forceUpdate && !HasContentChanges(ImportComparer.Get(variantContent), compareValue) && !args.IsCreateOperation && !saveImages && !saveFiles)
        {
            return;
        }

        variantContent.SetProperty("title", importVariant.Title);

        if (!string.IsNullOrEmpty(importVariant.SKU))
        {
            variantContent.SetValue("sku", importVariant.SKU);
        }

        if (variantContent.HasProperty("description") && !importVariant.PreserveExistingValues)
        {
            variantContent.SetProperty("description", importVariant.Description);
        }

        if (importVariant.SortOrder.HasValue)
        {
            variantContent.SortOrder = importVariant.SortOrder.Value;
        }

        variantContent.SetValue(Configuration.ImportAliasIdentifier, importVariant.Identifier);

        if (!databasePrices && importVariant.Price.Any())
        {
            foreach (var price in importVariant.Price)
            {
                variantContent.SetPrice(price.StoreAlias, price.Currency, price.Price);
            }
        }
        if (importVariant.Vat.HasValue)
        {
            variantContent.SetValue("vat", importVariant.Vat);
        }

        if (importVariant.EnableBackorder.HasValue && variantContent.HasProperty("enableBackorder"))
        {
            variantContent.SetValue("enableBackorder", importVariant.EnableBackorder.Value);
        }

        if (importVariant.AdditionalProperties != null && importVariant.AdditionalProperties.Any())
        {
            foreach (var property in importVariant.AdditionalProperties)
            {
                variantContent.SetAdditionalProperty(property.Key, property.Value);
            }
        }

        ImportComparer.Set(variantContent, compareValue);

        variantContent.Name = importVariant.NodeName;

        if (!TrySaveVariant(variantContent, importVariant, syncUser, args.IsCreateOperation, recycleBinNode, productProcessNode, productContent))
        {
            return;
        }

        variantsSaved.Add(importVariant);
        
    }

    private bool TrySaveVariant(IContent variantContent, ImportVariant importVariant, int syncUser, bool create, IContent? recycleBinNode = null, IContent? productProcessNode = null, IContent? productContent = null)
    {
        try
        {
            SaveEvent(variantContent, importVariant, importVariant.SaveEvent, importVariant.PreservePublishStatus, syncUser, create, recycleBinNode, productProcessNode, productContent);
            return true;
        }
        catch (InvalidOperationException ex) when (ex.Message == "Cannot save a non-current version.")
        {
            _logger.LogWarning(ex, "Skipping variant with non-current version. Id: {VariantId} Identifier: {Identifier} SKU: {SKU}", variantContent.Id, importVariant.Identifier, importVariant.SKU);
            return false;
        }
    }

    private const int StockFlushSize = 200;

    private readonly List<Ekom.Models.StockSetRequest> _pendingStock = new();

    // Stock changes are collected and written in batches: one transaction per batch instead of one per value.
    private void QueueStock(Guid key, string? storeAlias, decimal value)
    {
        _pendingStock.Add(new Ekom.Models.StockSetRequest(key, storeAlias, value));
        if (_pendingStock.Count >= StockFlushSize)
        {
            FlushPendingStock();
        }
    }

    // Stock is independent of the content save, so a failed batch is logged and never fails the sync.
    private void FlushPendingStock()
    {
        if (_pendingStock.Count == 0)
        {
            return;
        }

        var requests = _pendingStock.ToList();
        _pendingStock.Clear();

        try
        {
            _stock.SetStockAsync(requests).GetAwaiter().GetResult();
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Failed to write {Count} stock values from the import", requests.Count);
        }
    }

    private void SaveWarehouseStock(string? sku, List<ImportWarehouseStock> warehouseStock)
    {
        if (string.IsNullOrWhiteSpace(sku) || !warehouseStock.Any())
        {
            return;
        }

        WarehouseStockBatchResult result = _warehouse.UpdateAsync(warehouseStock
                .Select(stock => new WarehouseStockMutationRequest
                {
                    StoreAlias = stock.StoreAlias,
                    WarehouseKey = stock.WarehouseKey,
                    Sku = sku,
                    Operation = stock.Clear
                        ? WarehouseStockMutationOperation.Clear
                        : WarehouseStockMutationOperation.Set,
                    Balance = stock.Clear ? null : stock.Balance,
                }))
            .GetAwaiter()
            .GetResult();

        if (result.Failed > 0)
        {
            string errors = string.Join("; ", result.Entries
                .Where(entry => entry.Status == WarehouseStockMutationStatus.Failed)
                .Select(entry => $"{entry.StoreAlias}/{entry.WarehouseKey}/{entry.Sku}: {entry.Error}"));
            throw new InvalidOperationException($"One or more warehouse stock imports failed: {errors}");
        }
    }

    private bool ImportMedia(IContent content, List<IImportMedia> importMedias, List<IMedia>? allUmbracoMedia, ImportMediaIndex? mediaIndex, ImportMediaTypes mediaType = ImportMediaTypes.Image, ImportMediaContentTypes contentTypeAlias = ImportMediaContentTypes.images, bool saveContent = false, int syncUser = -1, bool preserveExistingValues = false)
    {
        if (allUmbracoMedia == null)
        {
            return false;
        }

        mediaIndex ??= new ImportMediaIndex(allUmbracoMedia);

        var currentImages = (content.GetValue<string>(contentTypeAlias.ToString()) ?? "").TrimStart(',');

        var currentImagesUdi = new List<string>();

        if (currentImages.StartsWith("[", StringComparison.InvariantCultureIgnoreCase))
        {
            try
            {
                var mediaObjects = System.Text.Json.JsonSerializer.Deserialize<List<MediaObject>>(currentImages);

                if (mediaObjects != null && mediaObjects.Any())
                {
                    currentImagesUdi.AddRange(mediaObjects.Select(x => "umb://media/" + x.MediaKey.Replace("-", "")));
                    currentImages = string.Join(",", currentImagesUdi);
                }
            } catch
            {
                _logger.LogWarning($"Could not parse media json value on product {content.Id}. Value: {currentImages}");
                currentImagesUdi.Clear();
                currentImages = "";
            }
        }
        else
        {
            currentImagesUdi.AddRange(currentImages.Split(',').Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        var currentImagesCount = currentImagesUdi.Count;

        if (preserveExistingValues && currentImagesCount > 0)
        {
            return false;
        }

        var newImages = new List<string>();

        var sortedMedias = importMedias
            .Select((media, index) => new { media, index })
            .OrderBy(x => x.media.SortOrder.HasValue ? x.media.SortOrder.Value : int.MaxValue)
            .ThenBy(x => x.index)
            .Select(x => x.media);

        foreach (var media in sortedMedias)
        {
            if (media is ImportMediaFromUdi importMedia)
            {
                AddUdiIfNotExist(newImages, importMedia.Udi);
            }
            else if (media is ImportMediaFromExternalUrl externalUrlMedia)
            {
                var compareValue = externalUrlMedia.Comparer ?? ComputeSha256Hash(externalUrlMedia, new string[] { "Action", "SortOrder" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, externalUrlMedia.Identifier, compareValue);

                if (media.Action == ImportMediaAction.Add)
                {
                    if (umbMedia == null)
                    {
                        // Create
                        umbMedia = _importMediaService.ImportMediaFromExternalUrl(externalUrlMedia, compareValue, mediaType, externalUrlMedia.Identifier, syncUser);

                        if (umbMedia != null)
                        {
                            allUmbracoMedia.Add(umbMedia);
                            mediaIndex.Add(umbMedia);
                            AddUdiIfNotExist(newImages, umbMedia.GetUdi().ToString());
                        }

                    } else
                    {   // Update


                        umbMedia = mediaIndex.FindByComparer(mediaType, compareValue);

                        // If the media is not found by comparer we need to create a new media
                        if (umbMedia == null)
                        {
                            umbMedia = _importMediaService.ImportMediaFromExternalUrl(externalUrlMedia, compareValue, mediaType, externalUrlMedia.Identifier, syncUser);

                            if (umbMedia != null)
                            {
                                allUmbracoMedia.Add(umbMedia);
                                mediaIndex.Add(umbMedia);
                                AddUdiIfNotExist(newImages, umbMedia.GetUdi().ToString());
                            }

                        } else
                        {
                            // If comparer is the same probably the sort order has just changed so we just want to change the order.
                            _importMediaService.UpdateMediaSortOrder(umbMedia, externalUrlMedia);
                            AddUdiIfNotExist(newImages, umbMedia.GetUdi().ToString());
                        }

                    } 

                } else if (media.Action == ImportMediaAction.Delete) {

                    if (umbMedia != null)
                    {
                        RemoveUdiIfExist(newImages, umbMedia.GetUdi().ToString());
                    }
                }

            }
            else if (media is ImportMediaFromBytes bytesMedia)
            {
                var compareValue = bytesMedia.Comparer ?? ComputeSha256Hash(bytesMedia, new string[] { "Bytes", "SortOrder" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, bytesMedia.Identifier, compareValue);

                if (umbMedia == null)
                {
                    umbMedia = _importMediaService.ImportMediaFromBytes(bytesMedia, compareValue, mediaType, bytesMedia.Identifier, syncUser);
                    allUmbracoMedia.Add(umbMedia);
                    mediaIndex.Add(umbMedia);
                }

                AddUdiIfNotExist(newImages, umbMedia.GetUdi().ToString());
            }
            else if (media is ImportMediaFromBase64 base64Media)
            {
                var compareValue = base64Media.Comparer ?? ComputeSha256Hash(base64Media, new string[] { "Base64", "SortOrder" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, base64Media.Identifier, compareValue);

                if (umbMedia == null)
                {
                    umbMedia = _importMediaService.ImportMediaFromBase64(base64Media, compareValue, mediaType, base64Media.Identifier, syncUser);
                    allUmbracoMedia.Add(umbMedia);
                    mediaIndex.Add(umbMedia);
                }

                AddUdiIfNotExist(newImages, umbMedia.GetUdi().ToString());
            }
        }

        if (newImages.Count == 0 && currentImagesCount == 0)
        {
            return false;
        }

        var importedImages = SortImages(newImages.DistinctBy(x => x).ToList(), allUmbracoMedia, mediaIndex);

        if (currentImages != importedImages)
        {
            content.SetValue(contentTypeAlias.ToString(), importedImages);

            if (saveContent)
            {

                if (content.Published)
                {
                    _contentService.SaveAndPublish(content, userId: syncUser);
                } else
                {
                    _contentService.Save(content, userId: syncUser);
                }
                
            }

            return true;
        }
        return false;
    }
    private List<string> GetCurrentMediaUdis(IContent content, ImportMediaContentTypes contentTypeAlias)
    {
        var currentImages = (content.GetValue<string>(contentTypeAlias.ToString()) ?? "").TrimStart(',');
        var currentImagesUdi = new List<string>();

        if (currentImages.StartsWith("[", StringComparison.InvariantCultureIgnoreCase))
        {
            try
            {
                var mediaObjects = System.Text.Json.JsonSerializer.Deserialize<List<MediaObject>>(currentImages);

                if (mediaObjects != null && mediaObjects.Any())
                {
                    currentImagesUdi.AddRange(mediaObjects.Select(x => "umb://media/" + x.MediaKey.Replace("-", "")));
                }
            }
            catch
            {
                _logger.LogWarning($"Could not parse media json value on product {content.Id}. Value: {currentImages}");
                currentImagesUdi.Clear();
            }
        }
        else
        {
            currentImagesUdi.AddRange(currentImages.Split(',').Where(x => !string.IsNullOrWhiteSpace(x)));
        }

        return currentImagesUdi;
    }

    private static void ValidateReplacementMedia(List<IImportMedia> importMedias)
    {
        ArgumentNullException.ThrowIfNull(importMedias);
        foreach (var media in importMedias)
        {
            if (media is not (ImportMediaFromUdi or ImportMediaFromExternalUrl or ImportMediaFromBytes or ImportMediaFromBase64)
                || media.Action != ImportMediaAction.Add)
            {
                throw new ArgumentException("Media replacement requires supported media with Add actions.", nameof(importMedias));
            }
        }
    }

    private bool ImportSingleMedia(IContent content, List<IImportMedia> importMedias, List<IMedia>? allUmbracoMedia, ImportMediaIndex? mediaIndex, ImportMediaTypes mediaType = ImportMediaTypes.Image, ImportMediaContentTypes contentTypeAlias = ImportMediaContentTypes.images, bool saveContent = false, int syncUser = -1, bool replaceExisting = false)
    {
        if (replaceExisting) ValidateReplacementMedia(importMedias);

        if (allUmbracoMedia == null)
        {
            if (replaceExisting) throw new InvalidOperationException("Media replacement requires a media lookup.");
            return false;
        }

        mediaIndex ??= new ImportMediaIndex(allUmbracoMedia);

        var currentMediaValue = content.GetValue<string>(contentTypeAlias.ToString()) ?? "";
        var currentImages = currentMediaValue.TrimStart(',');
        var currentImagesUdi = GetCurrentMediaUdis(content, contentTypeAlias);
        if (replaceExisting && currentImagesUdi.Count == 0)
        {
            // An explicit empty replacement also clears malformed or empty picker payloads.
            currentImages = currentMediaValue;
        }
        else if (currentImages.StartsWith("[", StringComparison.InvariantCultureIgnoreCase))
        {
            currentImages = string.Join(",", currentImagesUdi);
        }

        var currentImagesCount = currentImagesUdi.Count;

        if (replaceExisting)
        {
            // Build a separate candidate list; never clear the field before all inputs succeed.
            currentImagesUdi.Clear();
            foreach (var udiMedia in importMedias.OfType<ImportMediaFromUdi>())
            {
                var media = mediaIndex.FindByUdi(udiMedia.Udi);
                if (media == null || media.ContentType.Alias != mediaType.ToString())
                {
                    throw new InvalidOperationException($"Media replacement on content {content.Id} could not resolve incoming media of type {mediaType} under the supplied root.");
                }
            }
        }

        var sortedMedias = importMedias
            .Select((media, index) => new { media, index })
            .OrderBy(x => x.media.SortOrder.HasValue ? x.media.SortOrder.Value : int.MaxValue)
            .ThenBy(x => x.index)
            .Select(x => x.media);

        foreach (var media in sortedMedias)
        {
            if (media is ImportMediaFromUdi importMedia)
            {
                if (media.Action == ImportMediaAction.Add)
                {
                    AddUdiIfNotExist(currentImagesUdi, importMedia.Udi);
                }
                else if (media.Action == ImportMediaAction.Delete)
                {
                    RemoveUdiIfExist(currentImagesUdi, importMedia.Udi);
                }
            }
            else if (media is ImportMediaFromExternalUrl externalUrlMedia)
            {
                var compareValue = externalUrlMedia.Comparer ?? ComputeSha256Hash(externalUrlMedia, new string[] { "Action", "SortOrder" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, externalUrlMedia.Identifier, compareValue);

                if (media.Action == ImportMediaAction.Add)
                {
                    if (umbMedia == null)
                    {
                        // Create
                        umbMedia = _importMediaService.ImportMediaFromExternalUrl(externalUrlMedia, compareValue, mediaType, externalUrlMedia.Identifier, syncUser);

                        if (replaceExisting && umbMedia == null)
                        {
                            throw new InvalidOperationException($"Media replacement on content {content.Id} could not import incoming media.");
                        }

                        if (umbMedia != null)
                        {
                            allUmbracoMedia.Add(umbMedia);
                            mediaIndex.Add(umbMedia);
                            AddUdiIfNotExist(currentImagesUdi, umbMedia.GetUdi().ToString());
                        }

                    }
                    else
                    {   // Update

                        // Remove media
                        RemoveUdiIfExist(currentImagesUdi, umbMedia.GetUdi().ToString());

                        umbMedia = mediaIndex.FindByComparer(mediaType, compareValue);

                        // If the media is not found by comparer we need to create a new media
                        if (umbMedia == null)
                        {
                            umbMedia = _importMediaService.ImportMediaFromExternalUrl(externalUrlMedia, compareValue, mediaType, externalUrlMedia.Identifier, syncUser);

                            if (replaceExisting && umbMedia == null)
                            {
                                throw new InvalidOperationException($"Media replacement on content {content.Id} could not import incoming media.");
                            }

                            if (umbMedia != null)
                            {
                                allUmbracoMedia.Add(umbMedia);
                                mediaIndex.Add(umbMedia);
                                AddUdiIfNotExist(currentImagesUdi, umbMedia.GetUdi().ToString());
                            }

                        }
                        else
                        {
                            // If comparer is the same probably the sort order has just changed so we just want to change the order.
                            _importMediaService.UpdateMediaSortOrder(umbMedia, externalUrlMedia);
                            AddUdiIfNotExist(currentImagesUdi, umbMedia.GetUdi().ToString());
                        }

                    }

                }
                else if (media.Action == ImportMediaAction.Delete)
                {

                    if (umbMedia != null)
                    {
                        RemoveUdiIfExist(currentImagesUdi, umbMedia.GetUdi().ToString());
                    }
                }

            }
            else if (media is ImportMediaFromBytes bytesMedia)
            {
                var compareValue = bytesMedia.Comparer ?? ComputeSha256Hash(bytesMedia, new string[] { "Bytes" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, bytesMedia.Identifier, compareValue);

                if (umbMedia == null)
                {
                    umbMedia = _importMediaService.ImportMediaFromBytes(bytesMedia, compareValue, mediaType, bytesMedia.Identifier, syncUser);
                    allUmbracoMedia.Add(umbMedia);
                    mediaIndex.Add(umbMedia);
                }

                AddUdiIfNotExist(currentImagesUdi, umbMedia.GetUdi().ToString());
            }
            else if (media is ImportMediaFromBase64 base64Media)
            {
                var compareValue = base64Media.Comparer ?? ComputeSha256Hash(base64Media, new string[] { "Base64" });

                var umbMedia = mediaIndex.FindByIdentifierOrComparer(mediaType, base64Media.Identifier, compareValue);

                if (umbMedia == null)
                {
                    umbMedia = _importMediaService.ImportMediaFromBase64(base64Media, compareValue, mediaType, base64Media.Identifier, syncUser);
                    allUmbracoMedia.Add(umbMedia);
                    mediaIndex.Add(umbMedia);
                }

                AddUdiIfNotExist(currentImagesUdi, umbMedia.GetUdi().ToString());
            }
        }

        if (!replaceExisting && currentImagesCount == 0 && currentImagesUdi.Count == 0)
        {
            return false;
        }

        if (replaceExisting && currentImagesUdi.Any(udi => mediaIndex.FindByUdi(udi) == null))
        {
            throw new InvalidOperationException($"Media replacement on content {content.Id} could not resolve all incoming references.");
        }

        var importedImages = SortImages(currentImagesUdi.DistinctBy(x => x).ToList(), allUmbracoMedia, mediaIndex);

        if (currentImages != importedImages)
        {
            content.SetValue(contentTypeAlias.ToString(), importedImages);

            if (saveContent)
            {

                if (content.Published)
                {
                    _contentService.SaveAndPublish(content, userId: syncUser);
                }
                else
                {
                    _contentService.Save(content, userId: syncUser);
                }
                
            }

            return true;
        }
        return false;
    }
    private string SortImages(List<string> imagesUdi, List<IMedia> allUmbracoMedia, ImportMediaIndex? mediaIndex = null)
    {
        Dictionary<string, IMedia>? mediaDictionary = null;
        if (mediaIndex == null)
        {
            // Convert allUmbracoMedia to a dictionary for fast lookup
            mediaDictionary = allUmbracoMedia.ToDictionary(
                media => "umb://media/" + media.Key.ToString().Replace("-", "", StringComparison.InvariantCultureIgnoreCase)
            );
        }

        var images = new List<(IMedia Media, int SortOrder)>();

        // Populate images list with media and sort order
        foreach (var imageUdi in imagesUdi)
        {
            var imageNode = mediaIndex?.FindByUdi(imageUdi);
            if (imageNode != null || mediaDictionary?.TryGetValue(imageUdi, out imageNode) == true)
            {
                int sortOrder = imageNode.HasProperty("ekmSortOrder") &&
                                int.TryParse(imageNode.GetValue<string>("ekmSortOrder"), out var parsedOrder)
                                ? parsedOrder
                                : int.MaxValue;

                images.Add((imageNode, sortOrder));
            }
        }

        // Sort based on sortOrder, then join keys as a string
        var sortedImageUris = images
            .OrderBy(image => image.SortOrder)
            .Select(image => "umb://media/" + image.Media.Key.ToString().Replace("-", "", StringComparison.InvariantCultureIgnoreCase));

        return string.Join(",", sortedImageUris);
    }

    private void AddUdiIfNotExist(List<string> imagesUdi, string udi)
    {
        if (!imagesUdi.Contains(udi))
        {
            imagesUdi.Add(udi);
        }
    }
    private void RemoveUdiIfExist(List<string> imagesUdi, string udi)
    {
        if (imagesUdi.Contains(udi))
        {
            imagesUdi.Remove(udi);
        }
    }

    private sealed class ImportTreeOperationException : InvalidOperationException
    {
        internal ImportTreeOperationException(string message, Exception? innerException = null)
            : base(message, innerException)
        {
        }
    }

    private void MoveContent(IContent content, int parentId, int syncUser)
    {
        try
        {
            var result = _contentService.Move(content, parentId, syncUser);
            if (result?.Success != true)
                throw new ImportTreeOperationException($"Move failed or was cancelled for content {content.Id} to parent {parentId}: {result?.Result}.");
        }
        catch (Exception ex) when (ex is not ImportTreeOperationException)
        {
            // SaveProduct records normal errors; required moves must also stop descendant saves.
            throw new ImportTreeOperationException($"Could not move content {content.Id} to parent {parentId}.", ex);
        }
    }

    private void DeleteContent(IContent content, int syncUser)
    {
        var result = _contentService.Delete(content, syncUser);
        if (result?.Success != true)
            throw new ImportTreeOperationException($"Delete failed or was cancelled for content {content.Id}: {result?.Result}.");
    }

    private void UnpublishForRecycle(IContent content, int syncUser)
    {
        var result = _contentService.Unpublish(content, userId: syncUser);
        if (result?.Success != true)
            throw new ImportTreeOperationException($"Unpublish failed or was cancelled before recycling content {content.Id}: {result?.Result}.");
    }

    private void SaveEvent(
        IContent content,
        ImportBase importEntity,
        ImportSaveEntEnum saveEvent,
        bool preservePublishStatus,
        int syncUser,
        bool create,
        IContent? recycleBinNode = null,
        IContent? productProcessNode = null,
        IContent? productContent = null)
    {
        // If we should be in the processing area (e.g., coming from recycle bin), move FIRST.
        if (recycleBinNode != null
            && productProcessNode != null
            && content.ContentType.Alias == "ekmProduct"
            && content.ParentId == recycleBinNode.Id)
        {
            MoveContent(content, productProcessNode.Id, syncUser);
        }

        ApplyImportDates(content, importEntity);

        // The product's immediate parent determines staging for the product and its children.
        // Reuse the product already loaded by the import iteration; no per-child content lookups.
        var owningProduct = content.ContentType.Alias == "ekmProduct" ? content : productContent;
        if (owningProduct != null
            && (owningProduct.ParentId == productProcessNode?.Id || owningProduct.ParentId == recycleBinNode?.Id))
        {
            // Never attempt to publish or unpublish imports in either staging category.
            _contentService.Save(content, userId: syncUser);
            return;
        }

        switch (saveEvent)
        {
            case ImportSaveEntEnum.Unpublish:
                if (create)
                {
                    _contentService.Save(content, userId: syncUser);
                }
                else
                {
                    _contentService.Save(content, userId: syncUser);
                    _contentService.Unpublish(content, userId: syncUser);
                }
                return;

            case ImportSaveEntEnum.Save:
                _contentService.Save(content, userId: syncUser);
                return;

            case ImportSaveEntEnum.SavePublish:
            default:
                if (preservePublishStatus)
                {
                    if (content.Published)
                    {
                        _contentService.SaveAndPublish(content, userId: syncUser);
                    }
                    else
                    {
                        _contentService.Save(content, userId: syncUser);
                    }
                }
                else
                {
                    _contentService.SaveAndPublish(content, userId: syncUser);
                }
                return;
        }
    }

    private static void ApplyImportDates(IContent content, ImportBase importEntity)
    {
        if (importEntity.CreateDate.HasValue)
            content.CreateDate = importEntity.CreateDate.Value;

        if (importEntity.UpdateDate.HasValue)
            content.UpdateDate = importEntity.UpdateDate.Value;
    }

    /// <summary>
    /// Initializes critical content type data from a content service based on an optional parent key.
    /// Retrieves various content types (e.g., category, product, catalog) from the content service
    /// and optionally fetches the root content based on the provided parent key.
    /// </summary>
    /// <param name="parentKey">Optional GUID key representing the parent content. If provided, the method attempts to fetch the root content using this key. If not provided, it fetches the first untrashed catalog content.</param>
    /// <remarks>
    /// This method relies on `_contentTypeService` and `_contentService` being properly initialized.
    /// It throws an exception if any of the content types or the root content cannot be retrieved.
    /// </remarks>
    private void GetInitialData(Guid? parentKey)
    {
        productsSaved = new List<ImportProduct>();
        variantsSaved = new List<ImportVariant>();
        variantGroupsSaved = new List<ImportVariantGroup>();
        categoriesSaved = new List<ImportCategory>();
        _freshPriceKeys.Clear();

        // Initialize content types from the content service
        categoryContentType = _contentTypeService.Get("ekmCategory");
        productContentType = _contentTypeService.Get("ekmProduct");
        catalogContentType = _contentTypeService.Get("ekmCatalog");
        productVariantGroupContentType = _contentTypeService.Get("ekmProductVariantGroup");
        productVariantContentType = _contentTypeService.Get("ekmProductVariant");

        // Validate that all content types have been successfully retrieved
        ArgumentNullException.ThrowIfNull(categoryContentType);
        ArgumentNullException.ThrowIfNull(productContentType);
        ArgumentNullException.ThrowIfNull(catalogContentType);
        ArgumentNullException.ThrowIfNull(productVariantGroupContentType);
        ArgumentNullException.ThrowIfNull(productVariantContentType);

        // Retrieve the root content based on the provided parentKey or fetch the first untrashed catalog content
        if (parentKey.HasValue)
        {
            umbracoRootContent = _contentService.GetById(parentKey.Value);
        }
        else
        {
            umbracoRootContent = _contentService
                .GetPagedOfType(catalogContentType.Id, 0, 1, out var _, new Query<IContent>(_scopeProvider.SqlContext)
                .Where(x => !x.Trashed)).FirstOrDefault();
        }

        // Ensure the root content has been successfully retrieved
        ArgumentNullException.ThrowIfNull(umbracoRootContent);
    }

    private static Dictionary<string, IContent> BuildContentByIdentifier(IEnumerable<IContent> contents)
    {
        var indexed = new Dictionary<string, IContent>();

        foreach (var content in contents)
        {
            if (!content.HasProperty(Configuration.ImportAliasIdentifier))
                continue;

            var identifier = content.GetValue<string>(Configuration.ImportAliasIdentifier);
            if (string.IsNullOrEmpty(identifier))
                continue;

            indexed.TryAdd(identifier, content);
        }

        return indexed;
    }

    private static Dictionary<int, List<IContent>> BuildChildrenByParentId(IEnumerable<IContent> contents)
    {
        var indexed = new Dictionary<int, List<IContent>>();

        foreach (var content in contents)
        {
            GetIndexedChildren(indexed, content.ParentId).Add(content);
        }

        return indexed;
    }

    private static List<IContent> GetIndexedChildren(Dictionary<int, List<IContent>> indexed, int parentId)
    {
        if (!indexed.TryGetValue(parentId, out var children))
        {
            children = new List<IContent>();
            indexed[parentId] = children;
        }

        return children;
    }

    private static void MoveIndexedContent(Dictionary<int, List<IContent>> indexed, IContent content, int oldParentId, int newParentId)
    {
        if (indexed.TryGetValue(oldParentId, out var oldChildren))
        {
            oldChildren.Remove(content);
        }

        GetIndexedChildren(indexed, newParentId).Add(content);
    }

    /// <summary>
    /// Gets an existing content item from a list of Umbraco content by its identifier or creates a new one if it doesn't exist.
    /// </summary>
    /// <param name="contenType">The content type to create</param>
    /// <param name="allContent">The list of all content items to search through.</param>
    /// <param name="nodeName">The name for the new content node if creation is needed.</param>
    /// <param name="identifer">The identifier to search for in the existing content items. Cannot be null.</param>
    /// <param name="parentContent">The parent content under which the new content should be created if needed.</param>
    /// <param name="syncUser">Id of the user doing changes</param>
    /// <param name="create">Outputs true if a new content item was created, false otherwise.</param>
    /// <returns>The found or newly created content item.</returns>
    private IContent? GetOrCreateContent(IContentType? contenType, List<IContent> allContent, string nodeName, string identifer, IContent parentContent, int syncUser, out bool create)
    {
        ArgumentNullException.ThrowIfNull(contenType);
        ArgumentNullException.ThrowIfNull(nodeName);
        ArgumentNullException.ThrowIfNull(identifer);
        ArgumentNullException.ThrowIfNull(parentContent);

        create = false;
        var content = allContent.FirstOrDefault(x => x.GetValue<string>(Configuration.ImportAliasIdentifier) == identifer);

        if (content != null && content.HasProperty("ekmDisableSync") && content.GetValue<bool>("ekmDisableSync"))
        {
            return null;
        }

        if (content == null)
        {
            try
            {
                content = _contentService.Create(nodeName, parentContent.Id, contenType, syncUser);
                create = true;
            } catch(Exception ex)
            {
                _logger.LogError(ex, $"Could not create {contenType.Alias} node with name {nodeName} under parent {parentContent.Id}. Message: {ex.Message}");
            }

        }

        return content;
    }

    private const int PriceRefreshChunkSize = 200;

    // Node keys whose table prices were read from the database in the current chunk of a bulk sync.
    private readonly HashSet<Guid> _freshPriceKeys = new();

    private void SaveDatabasePrices(IContent content, IEnumerable<ImportPrice> prices)
    {
        var mutations = prices.Select(price => new Ekom.Models.PriceMutation(
            content.Key, price.StoreAlias, price.Currency, price.Price)).ToList();

        // Validation still runs here. The per-node transaction is only skipped when this chunk's
        // bulk read already shows the table holding exactly these prices.
        if (_freshPriceKeys.Contains(content.Key) && API.Prices.Instance.IsCurrent(mutations))
        {
            return;
        }

        // Atomic validation/write completes before any save or publish, including new content.
        API.Prices.Instance.Apply(mutations);
    }

    /// <summary>
    /// Reads the table prices for the next chunk of products, their variant groups and variants in one query,
    /// so unchanged prices do not each open a transaction.
    /// </summary>
    private void RefreshChunkPrices(
        List<ImportProduct> products,
        int start,
        Dictionary<string, IContent> productsByIdentifier,
        Dictionary<int, List<IContent>> nodesByParentId)
    {
        _freshPriceKeys.Clear();
        var end = Math.Min(start + PriceRefreshChunkSize, products.Count);

        for (var i = start; i < end; i++)
        {
            if (!productsByIdentifier.TryGetValue(products[i].Identifier, out var product) || product.Key == Guid.Empty)
            {
                continue;
            }

            _freshPriceKeys.Add(product.Key);
            if (!nodesByParentId.TryGetValue(product.Id, out var variantGroups))
            {
                continue;
            }

            foreach (var variantGroup in variantGroups)
            {
                if (!nodesByParentId.TryGetValue(variantGroup.Id, out var variants))
                {
                    continue;
                }

                foreach (var variant in variants)
                {
                    if (variant.Key != Guid.Empty) _freshPriceKeys.Add(variant.Key);
                }
            }
        }

        if (_freshPriceKeys.Count > 0)
        {
            API.Prices.Instance.Refresh(_freshPriceKeys);
        }
    }

    /// <summary>
    /// Determines whether there are any changes between the existing and new comparer values.
    /// </summary>
    /// <param name="existingComparerValue">The existing value to compare. Can be null.</param>
    /// <param name="newComparerValue">The new value to compare against the existing value.</param>
    /// <returns>True if there are changes between the existing and new values; otherwise, false.</returns>
    private bool HasContentChanges(string? existingComparerValue, string newComparerValue)
    {
        return existingComparerValue != newComparerValue;
    }

    // Json.NET caches type contracts per resolver instance, so a resolver per call
    // re-reflects every import model on every hash. Reuse one per ignore list.
    private static readonly System.Collections.Concurrent.ConcurrentDictionary<string, JsonSerializerSettings> _hashSettings = new(StringComparer.Ordinal);

    private static JsonSerializerSettings GetHashSettings(string[]? propertiesToIgnore)
    {
        var cacheKey = propertiesToIgnore == null ? string.Empty : string.Join("|", propertiesToIgnore);

        return _hashSettings.GetOrAdd(cacheKey, _ =>
        {
            var resolver = new ImportSerializeContractResolver();

            if (propertiesToIgnore != null)
            {
                foreach (var propertyName in propertiesToIgnore)
                {
                    resolver.IgnorePropertyByName(propertyName);
                }
            }

            return new JsonSerializerSettings
            {
                ContractResolver = resolver
            };
        });
    }

    private string ComputeSha256Hash(object o, string[]? propertiesToIgnore = null)
    {
        var json = JsonConvert.SerializeObject(o, GetHashSettings(propertiesToIgnore));

        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(json))).ToLowerInvariant();
    }
    private IContent? GetMediaSyncContent(IContentType? contentType, string identifier)
    {
        ArgumentNullException.ThrowIfNull(contentType);

        // Media-only sync is catalog-wide and includes unpublished and sync-disabled content.
        using var scope = _scopeProvider.CreateScope(autoComplete: true);
        var contentIds = scope.Database.Fetch<int>(@"SELECT DISTINCT n.id
FROM umbracoNode n
INNER JOIN umbracoContent c ON c.nodeId = n.id
INNER JOIN umbracoContentVersion cv ON cv.nodeId = n.id AND cv.[current] = 1
INNER JOIN umbracoPropertyData pd ON pd.versionId = cv.id
INNER JOIN cmsPropertyType pt ON pt.id = pd.propertyTypeId
WHERE n.trashed = 0
  AND c.contentTypeId = @0
  AND pt.alias = @1
  AND pd.varcharValue = @2", contentType.Id, Configuration.ImportAliasIdentifier, identifier);

        if (contentIds.Count == 0)
        {
            return null;
        }

        // Keep Umbraco's existing ordering if multiple nodes share an identifier.
        return _contentService.GetPagedOfType(contentType.Id, 0, int.MaxValue, out _,
                new Query<IContent>(_scopeProvider.SqlContext).Where(x => !x.Trashed && contentIds.Contains(x.Id)))
            .FirstOrDefault(x => x.GetValue<string>(Configuration.ImportAliasIdentifier) == identifier);
    }
    /// <summary>
    /// Finds the single node an update sync targets without loading the rest of the catalog.
    /// Matches what a scan of <see cref="GetAllEkomNodes"/> would return: the first sync-enabled,
    /// untrashed node of the type under the root, in descendant order, with this exact identifier.
    /// </summary>
    private IContent? GetUpdateSyncContent(IContentType? contentType, string? identifier)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        if (string.IsNullOrEmpty(identifier))
        {
            return null;
        }

        var root = umbracoRootContent;
        if (!root.Trashed
            && root.ContentType.Id == contentType.Id
            && !root.GetValue<bool>("ekmDisableSync")
            && root.GetValue<string>(Configuration.ImportAliasIdentifier) == identifier)
        {
            return root;
        }

        using var scope = _scopeProvider.CreateScope(autoComplete: true);
        var contentIds = scope.Database.Fetch<int>(@"SELECT DISTINCT n.id
FROM umbracoNode n
INNER JOIN umbracoContent c ON c.nodeId = n.id
INNER JOIN umbracoContentVersion cv ON cv.nodeId = n.id AND cv.[current] = 1
INNER JOIN umbracoPropertyData pd ON pd.versionId = cv.id
INNER JOIN cmsPropertyType pt ON pt.id = pd.propertyTypeId
WHERE n.trashed = 0
  AND n.path LIKE @0
  AND c.contentTypeId = @1
  AND pt.alias = @2
  AND pd.varcharValue = @3", $"%,{root.Id},%", contentType.Id, Configuration.ImportAliasIdentifier, identifier);

        if (contentIds.Count == 0)
        {
            return null;
        }

        // Hydrate through the same descendant query as a full load so duplicates resolve in the same order.
        return _contentService.GetPagedDescendants(root.Id, 0, int.MaxValue, out _,
                new Query<IContent>(_scopeProvider.SqlContext).Where(x => !x.Trashed && contentIds.Contains(x.Id)))
            .FirstOrDefault(x => !x.GetValue<bool>("ekmDisableSync")
                && x.GetValue<string>(Configuration.ImportAliasIdentifier) == identifier);
    }

    private List<IContent> GetAllEkomNodes(int pageSize = 2_000)
    {
        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var all = new List<IContent>(capacity: pageSize * 2);
        if (!umbracoRootContent.Trashed && !umbracoRootContent.GetValue<bool>("ekmDisableSync"))
            all.Add(umbracoRootContent);

        var filter = new Query<IContent>(_scopeProvider.SqlContext)
            .Where(x => !x.Trashed);

        long pageIndex = 0;
        long descendantCount = 0;

        while (true)
        {
            var batch = _contentService.GetPagedDescendants(
                umbracoRootContent.Id,
                pageIndex,
                pageSize,
                out var totalRecords,
                filter);

            var list = batch as IList<IContent> ?? batch.ToList();
            if (list.Count == 0)
                break;

            descendantCount += list.Count;
            all.AddRange(list.Where(x => !x.GetValue<bool>("ekmDisableSync")));

            if (descendantCount >= totalRecords)
                break;

            pageIndex++;
        }

        return all;
    }

    private List<IContent> GetProductSyncNodes(List<IContent> categories, IContent? product)
    {
        var nodes = new List<IContent>(categories.Count);
        nodes.AddRange(categories);

        if (product == null)
        {
            return nodes;
        }

        var variantGroups = GetSyncEnabledChildren(product.Id);
        nodes.AddRange(variantGroups);

        foreach (var variantGroup in variantGroups)
        {
            nodes.AddRange(GetSyncEnabledChildren(variantGroup.Id));
        }

        return nodes;
    }

    private List<IContent> GetSyncEnabledChildren(int parentId)
    {
        return _contentService.GetPagedChildNodes(parentId, 0, int.MaxValue, out _, new Query<IContent>(_scopeProvider.SqlContext)
                .Where(x => !x.Trashed))
            .Where(x => !x.GetValue<bool>("ekmDisableSync"))
            .ToList();
    }

    private List<IContent> GetContentByIdentifiers(IContentType? contentType, IEnumerable<string>? identifiers, int? parentId = null)
    {
        ArgumentNullException.ThrowIfNull(contentType);
        ArgumentNullException.ThrowIfNull(umbracoRootContent);

        var requestedIdentifiers = identifiers?
            .Where(identifier => !string.IsNullOrWhiteSpace(identifier))
            .Distinct(StringComparer.Ordinal)
            .ToList() ?? new List<string>();

        if (requestedIdentifiers.Count == 0)
        {
            return new List<IContent>();
        }

        var contentByIdentifier = new Dictionary<string, IContent>(StringComparer.Ordinal);
        var root = umbracoRootContent;
        if (!parentId.HasValue
            && !root.Trashed
            && root.ContentType.Id == contentType.Id
            && !root.GetValue<bool>("ekmDisableSync")
            && root.GetValue<string>(Configuration.ImportAliasIdentifier) is { } rootIdentifier
            && requestedIdentifiers.Contains(rootIdentifier, StringComparer.Ordinal))
        {
            contentByIdentifier.TryAdd(rootIdentifier, root);
        }

        using var scope = _scopeProvider.CreateScope(autoComplete: true);
        var parentFilter = parentId.HasValue ? "\n  AND n.parentId = @4" : string.Empty;
        var query = $@"SELECT n.id
FROM umbracoNode n
INNER JOIN umbracoContent c ON c.nodeId = n.id
INNER JOIN umbracoContentVersion cv ON cv.nodeId = n.id AND cv.[current] = 1
INNER JOIN umbracoPropertyData pd ON pd.versionId = cv.id
INNER JOIN cmsPropertyType pt ON pt.id = pd.propertyTypeId
WHERE n.trashed = 0
  AND n.path LIKE @0
  AND c.contentTypeId = @1
  AND pt.alias = @2
  AND pd.varcharValue IN (@3){parentFilter}";
        object[] queryParameters = parentId.HasValue
            ? [$"%,{root.Id},%", contentType.Id, Configuration.ImportAliasIdentifier, requestedIdentifiers, parentId.Value]
            : [$"%,{root.Id},%", contentType.Id, Configuration.ImportAliasIdentifier, requestedIdentifiers];
        var contentIds = scope.Database.Fetch<int>(query, queryParameters);

        foreach (var contentId in contentIds)
        {
            var content = _contentService.GetById(contentId);
            if (content == null
                || content.Trashed
                || content.GetValue<bool>("ekmDisableSync")
                || content.GetValue<string>(Configuration.ImportAliasIdentifier) is not { } identifier
                || !requestedIdentifiers.Contains(identifier, StringComparer.Ordinal))
            {
                continue;
            }

            contentByIdentifier.TryAdd(identifier, content);
        }

        return contentByIdentifier.Values.ToList();
    }

    private List<IMedia> GetMediaSyncMedia(IMedia rootMedia, IContent content, List<IImportMedia> importMedias, ImportMediaContentTypes contentTypeAlias)
    {
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        var comparers = new HashSet<string>(StringComparer.Ordinal);
        var keys = new HashSet<Guid>();

        AddMediaReferences(importMedias, identifiers, comparers, keys, singleMedia: true);
        // Untouched references must be available to SortImages, not just incoming media.
        foreach (var udi in GetCurrentMediaUdis(content, contentTypeAlias))
        {
            AddMediaUdiKey(udi, keys);
        }

        return _importMediaService.GetUmbracoMediaFiles(rootMedia, identifiers, comparers, keys, preserveDescendantOrder: true);
    }

    private List<IMedia> GetProductSyncMedia(IMedia rootMedia, ImportProduct importProduct)
    {
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        var comparers = new HashSet<string>(StringComparer.Ordinal);
        var keys = new HashSet<Guid>();

        AddMediaReferences(importProduct.Images, identifiers, comparers, keys);
        AddMediaReferences(importProduct.Files, identifiers, comparers, keys);

        foreach (var variantGroup in importProduct.VariantGroups)
        {
            AddVariantGroupMediaReferences(variantGroup, identifiers, comparers, keys);
        }

        return _importMediaService.GetUmbracoMediaFiles(rootMedia, identifiers, comparers, keys);
    }

    private List<IMedia> GetVariantGroupSyncMedia(IMedia rootMedia, ImportVariantGroup importVariantGroup)
    {
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        var comparers = new HashSet<string>(StringComparer.Ordinal);
        var keys = new HashSet<Guid>();

        AddVariantGroupMediaReferences(importVariantGroup, identifiers, comparers, keys);

        return _importMediaService.GetUmbracoMediaFiles(rootMedia, identifiers, comparers, keys);
    }

    private List<IMedia> GetVariantSyncMedia(IMedia rootMedia, ImportVariant importVariant)
    {
        var identifiers = new HashSet<string>(StringComparer.Ordinal);
        var comparers = new HashSet<string>(StringComparer.Ordinal);
        var keys = new HashSet<Guid>();

        AddMediaReferences(importVariant.Images, identifiers, comparers, keys);
        AddMediaReferences(importVariant.Files, identifiers, comparers, keys);

        return _importMediaService.GetUmbracoMediaFiles(rootMedia, identifiers, comparers, keys);
    }

    /// <summary>
    /// Single-item syncs preload only the media the incoming item names. Save handlers can add media
    /// afterwards, so anything the index does not hold is looked up under the root on first use.
    /// </summary>
    private Func<string?, string?, Guid?, List<IMedia>> CreateMediaResolver(IMedia rootMedia)
        => (identifier, comparer, key) => _importMediaService.GetUmbracoMediaFiles(
            rootMedia,
            identifier == null ? Array.Empty<string>() : new[] { identifier },
            comparer == null ? Array.Empty<string>() : new[] { comparer },
            key.HasValue ? new[] { key.Value } : Array.Empty<Guid>());

    private void AddVariantGroupMediaReferences(
        ImportVariantGroup variantGroup,
        ISet<string> identifiers,
        ISet<string> comparers,
        ISet<Guid> keys)
    {
        AddMediaReferences(variantGroup.Images, identifiers, comparers, keys);

        foreach (var variant in variantGroup.Variants)
        {
            AddMediaReferences(variant.Images, identifiers, comparers, keys);
            AddMediaReferences(variant.Files, identifiers, comparers, keys);
        }
    }

    private void AddMediaReferences(
        IEnumerable<IImportMedia> importMedias,
        ISet<string> identifiers,
        ISet<string> comparers,
        ISet<Guid> keys,
        bool singleMedia = false)
    {
        foreach (var importMedia in importMedias)
        {
            switch (importMedia)
            {
                case ImportMediaFromUdi udiMedia:
                    AddMediaUdiKey(udiMedia.Udi, keys);
                    break;
                case ImportMediaFromExternalUrl externalUrlMedia:
                    AddMediaReference(
                        externalUrlMedia.Identifier,
                        externalUrlMedia.Comparer ?? ComputeSha256Hash(externalUrlMedia, new[] { "Action", "SortOrder" }),
                        identifiers,
                        comparers);
                    break;
                case ImportMediaFromBytes bytesMedia:
                    AddMediaReference(
                        bytesMedia.Identifier,
                        bytesMedia.Comparer ?? ComputeSha256Hash(bytesMedia, singleMedia ? new[] { "Bytes" } : new[] { "Bytes", "SortOrder" }),
                        identifiers,
                        comparers);
                    break;
                case ImportMediaFromBase64 base64Media:
                    AddMediaReference(
                        base64Media.Identifier,
                        base64Media.Comparer ?? ComputeSha256Hash(base64Media, singleMedia ? new[] { "Base64" } : new[] { "Base64", "SortOrder" }),
                        identifiers,
                        comparers);
                    break;
            }
        }
    }

    private static void AddMediaUdiKey(string udi, ISet<Guid> keys)
    {
        const string mediaUdiPrefix = "umb://media/";
        if (udi.StartsWith(mediaUdiPrefix, StringComparison.OrdinalIgnoreCase)
            && Guid.TryParse(udi[mediaUdiPrefix.Length..], out var key))
        {
            keys.Add(key);
        }
    }

    private static void AddMediaReference(string? identifier, string comparer, ISet<string> identifiers, ISet<string> comparers)
    {
        if (!string.IsNullOrEmpty(identifier))
        {
            identifiers.Add(identifier);
        }

        if (!string.IsNullOrEmpty(comparer))
        {
            comparers.Add(comparer);
        }
    }

    private sealed class ImportMediaIndex
    {
        private readonly Dictionary<(string MediaType, string Identifier), IMedia> _mediaByIdentifier = new();
        private readonly Dictionary<(string MediaType, string Comparer), IMedia> _mediaByComparer = new();
        private readonly Dictionary<string, IMedia> _mediaByUdi = new();
        private readonly Func<string?, string?, Guid?, List<IMedia>>? _resolveMissing;
        private readonly HashSet<string> _resolved = new(StringComparer.Ordinal);

        public ImportMediaIndex(IEnumerable<IMedia> mediaItems, Func<string?, string?, Guid?, List<IMedia>>? resolveMissing = null)
        {
            _resolveMissing = resolveMissing;
            foreach (var media in mediaItems)
            {
                Add(media);
            }
        }

        // Each missing value is looked up once; a miss is remembered so it is not queried again.
        private bool TryResolve(string kind, string value, string? identifier = null, string? comparer = null, Guid? key = null)
        {
            if (_resolveMissing == null || !_resolved.Add(kind + ":" + value))
            {
                return false;
            }

            var found = _resolveMissing(identifier, comparer, key);
            foreach (var media in found)
            {
                Add(media);
            }

            return found.Count > 0;
        }

        public void Add(IMedia media)
        {
            var mediaType = media.ContentType.Alias;
            _mediaByUdi.TryAdd(media.GetUdi().ToString(), media);

            if (media.HasProperty("ekmIdentifier"))
            {
                var identifier = media.GetValue<string>("ekmIdentifier");
                if (!string.IsNullOrEmpty(identifier))
                {
                    _mediaByIdentifier.TryAdd((mediaType, identifier), media);
                }
            }

            if (media.HasProperty(Configuration.ImportAliasComparer) || media.HasProperty(Configuration.ImportAliasLegacyComparer))
            {
                var comparer = ImportComparer.Get(media);
                if (!string.IsNullOrEmpty(comparer))
                {
                    _mediaByComparer.TryAdd((mediaType, comparer), media);
                }
            }
        }

        public IMedia? FindByIdentifierOrComparer(ImportMediaTypes mediaType, string? identifier, string comparer)
        {
            var mediaTypeAlias = mediaType.ToString();

            if (!string.IsNullOrEmpty(identifier))
            {
                if (_mediaByIdentifier.TryGetValue((mediaTypeAlias, identifier), out var mediaByIdentifier)
                    || (TryResolve("identifier", identifier, identifier: identifier)
                        && _mediaByIdentifier.TryGetValue((mediaTypeAlias, identifier), out mediaByIdentifier)))
                {
                    return mediaByIdentifier;
                }
            }

            return FindByComparer(mediaType, comparer);
        }

        public IMedia? FindByComparer(ImportMediaTypes mediaType, string comparer)
        {
            var lookup = (mediaType.ToString(), comparer);
            if (_mediaByComparer.TryGetValue(lookup, out var media)
                || (!string.IsNullOrEmpty(comparer)
                    && TryResolve("comparer", comparer, comparer: comparer)
                    && _mediaByComparer.TryGetValue(lookup, out media)))
            {
                return media;
            }

            return null;
        }

        public IMedia? FindByUdi(string udi)
        {
            const string mediaUdiPrefix = "umb://media/";
            if (_mediaByUdi.TryGetValue(udi, out var media))
            {
                return media;
            }

            if (_resolveMissing != null
                && udi.StartsWith(mediaUdiPrefix, StringComparison.OrdinalIgnoreCase)
                && Guid.TryParse(udi[mediaUdiPrefix.Length..], out var key)
                && TryResolve("key", key.ToString("N"), key: key)
                && _mediaByUdi.TryGetValue(udi, out media))
            {
                return media;
            }

            return null;
        }
    }

    public class MediaObject
    {
        [JsonPropertyName("key")]
        public string Key { get; set; }
        [JsonPropertyName("mediaKey")]
        public string MediaKey { get; set; }
    }

    public class BackgroundScope : IDisposable
    {
        private readonly IServerMessenger _serverMessenger;

        public BackgroundScope(IServerMessenger serverMessenger)
        {
            _serverMessenger = serverMessenger;
        }

        public void Dispose()
        {
            if (_serverMessenger is BatchedDatabaseServerMessenger batchedDatabaseServerMessenger)
            {
                batchedDatabaseServerMessenger.SendMessages();
            }
        }
    }

    public List<ImportCategory>? GetAllCategories(ImportData importData) =>
        importData.Categories == null
            ? null
            : importData.Categories.SelectMany(GetFlattenedCategories).ToList();


    private IEnumerable<ImportCategory> GetFlattenedCategories(ImportCategory category) =>
        new[] { category }.Concat(category.SubCategories?.SelectMany(GetFlattenedCategories) ?? Enumerable.Empty<ImportCategory>());
}
