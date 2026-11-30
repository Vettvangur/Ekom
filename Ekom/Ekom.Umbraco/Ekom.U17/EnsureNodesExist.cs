using Ekom.Exceptions;
using Ekom.Models;
using Ekom.DataEditors;
using Ekom.Utilities;
using Microsoft.Extensions.Logging;
using System.Text.Json;
using Umbraco.Cms.Core;
using Umbraco.Cms.Core.Composing;
using Umbraco.Cms.Core.Models;
using Umbraco.Cms.Core.PropertyEditors;
using Umbraco.Cms.Core.Serialization;
using Umbraco.Cms.Core.Services;
using Umbraco.Cms.Core.Strings;
using Umbraco.Cms.Core.Web;

namespace Ekom.Umb;

class EnsureNodesExist : IAsyncComponent
{
    private readonly ILogger<EnsureNodesExist> _logger;
    private readonly Configuration _configuration;
    private readonly IContentService _contentService;
#if UMBRACO_18
    private readonly ITemplateService _templateService;
#else
    private readonly IFileService _fileService;
#endif
    private readonly IContentTypeService _contentTypeService;
    private readonly IDataTypeService _dataTypeService;
#if UMBRACO_18
    private readonly IDataTypeContainerService _dataTypeContainerService;
#endif
    private readonly PropertyEditorCollection _propertyEditorCollection;
    private readonly IUmbracoContextFactory _contextFactory;
    private readonly IShortStringHelper _shortStringHelper;
    private readonly IConfigurationEditorJsonSerializer _configurationEditorJsonSerializer;
    private readonly IRuntimeState _runtimeState;
    private const string ContentPickerEditorUiAlias = "Umb.PropertyEditorUi.ContentPicker";
    private const string MultipleTextStringEditorUiAlias = "Umb.PropertyEditorUi.MultipleTextString";
    private const string EkomCacheEditorUiAlias = "Ekom.PropertyEditorUi.Cache";
    private const string EkomCountryEditorUiAlias = "Ekom.PropertyEditorUi.Country";
    private const string EkomCurrencyEditorUiAlias = "Ekom.PropertyEditorUi.Currency";
    private const string EkomPriceEditorUiAlias = "Ekom.PropertyEditorUi.Price";
    private const string EkomPropertyEditorUiAlias = "Ekom.PropertyEditorUi.Property";
    private const string EkomSkuProductPickerEditorUiAlias = "Ekom.PropertyEditorUi.SkuProductPicker";
    private const string EkomStockEditorUiAlias = "Ekom.PropertyEditorUi.Stock";
    private const string EkomWarehouseEditorUiAlias = "Ekom.PropertyEditorUi.Warehouse";
    private const string EkomWarehouseStockEditorUiAlias = "Ekom.PropertyEditorUi.WarehouseStock";
    private const string EkomZoneEditorUiAlias = "Ekom.PropertyEditorUi.Zone";
    private static readonly JsonSerializerOptions ConfigurationSerializerOptions = new()
    {
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,
    };

    public EnsureNodesExist(
        ILogger<EnsureNodesExist> logger,
#if UMBRACO_18
        ITemplateService templateService,
#else
        IFileService fileService,
#endif
        IContentService contentService,
        IContentTypeService contentTypeService,
        IDataTypeService dataTypeService,
#if UMBRACO_18
        IDataTypeContainerService dataTypeContainerService,
#endif
        PropertyEditorCollection propertyEditorCollection,
        Configuration configuration,
        IUmbracoContextFactory contextFactory,
        IShortStringHelper shortStringHelper,
        IConfigurationEditorJsonSerializer configurationEditorJsonSerializer,
        IRuntimeState runtimeState)
    {
        _logger = logger;
#if UMBRACO_18
        _templateService = templateService;
#else
        _fileService = fileService;
#endif
        _contentService = contentService;
        _contentTypeService = contentTypeService;
        _dataTypeService = dataTypeService;
#if UMBRACO_18
        _dataTypeContainerService = dataTypeContainerService;
#endif
        _propertyEditorCollection = propertyEditorCollection;
        _configuration = configuration;
        _contextFactory = contextFactory;
        _shortStringHelper = shortStringHelper;
        _configurationEditorJsonSerializer = configurationEditorJsonSerializer;
        _runtimeState = runtimeState;
    }

    public Task InitializeAsync(bool isRestarting, CancellationToken cancellationToken)
    {
        if (_runtimeState.Level < RuntimeLevel.Run)
        {
            // If Installing or Upgrading, we don't want to run this
            return Task.CompletedTask;
        }

        _logger.LogDebug("Ensuring Umbraco nodes exist");

        try
        {
            ConfigureExistingEkomEditorUis();

            // Test for existence of Ekom root node
            if (!_contentService.GetRootContent().Any(x => x.ContentType.Alias == "ekom" && !x.Trashed))
            {
                #region Property Editors

                if (!_propertyEditorCollection.TryGet("Ekom.Stock", out IDataEditor? stockEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Stock property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Cache", out IDataEditor? cacheEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Cache property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Coupon", out IDataEditor? couponEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Coupon property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Range", out IDataEditor? rangeEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Range property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Price", out IDataEditor? priceEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Price property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Country", out IDataEditor? countryPicker))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Country property picker, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Zone", out IDataEditor? zonePicker))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Zone property picker, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Currency", out IDataEditor? currencyPicker))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Ekom Currency property picker, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Umbraco.MultiNodeTreePicker", out IDataEditor? multiNodeEditor))
                {
                    // Should never happen
                    throw new EnsureNodesException(
                        "Unable to find Umbraco.MultiNodeTreePicker property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Property", out IDataEditor? editor))
                {
                    throw new EnsureNodesException(
                        "Unable to find Ekom.Property property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Metafield", out IDataEditor? metafieldPicker))
                {
                    throw new EnsureNodesException(
                        "Unable to find Umbraco.Metafield property picker, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Ekom.Metavalue", out IDataEditor? metavalueEditor))
                {
                    throw new EnsureNodesException(
                        "Unable to find Umbraco.Metavalue property picker, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Umbraco.RadioButtonList", out IDataEditor? radioList))
                {
                    throw new EnsureNodesException(
                        "Unable to find Umbraco.RadioButtonList property editor, failed creating Ekom nodes.");
                }
                if (!_propertyEditorCollection.TryGet("Umbraco.MultipleTextstring", out IDataEditor? multipleTextstringEditor))
                {
                    throw new EnsureNodesException(
                        "Unable to find Umbraco.MultipleTextstring property editor, failed creating Ekom nodes.");
                }


                #endregion

                #region Templates

                var allTemplates = GetTemplates();

                var productTemplate = allTemplates.FirstOrDefault(x => x.Alias.ToLowerInvariant() == "product" || x.Alias.ToLowerInvariant() == "ekmproduct");
                var categoryTemplate = allTemplates.FirstOrDefault(x => x.Alias.ToLowerInvariant() == "category" || x.Alias.ToLowerInvariant() == "ekmcategory");

                var productTemplates = new List<ITemplate>();
                var categoryTemplates = new List<ITemplate>();

                if (productTemplate != null)
                {
                    productTemplates.Add(productTemplate);
                }

                if (categoryTemplate != null)
                {
                    categoryTemplates.Add(categoryTemplate);
                }

                #endregion

                #region Data Types

                var ekmDtContainer = EnsureDataTypeContainerExists();

                var booleanDt = GetDataType(new Guid("92897bc6-a5f3-4ffe-ae27-f2e7e33dda49"));
                var textstringDt = GetDataType(new Guid("0cc0eba1-9960-42c9-bf9b-60e150b429ae"));
                var numericDt = GetDataType(new Guid("2e6d3631-066e-44b8-aec4-96f09099b2b5"));
                var contentPickerDt = GetDataType(new Guid("fd1e0da5-5606-4862-b679-5d0cf3a52a59"));
                var mediaPickerDt = GetDataType(new Guid("4309a3ea-0d78-4329-a06c-c80b036af19a"));
                var multipleMediaPickerDt = GetDataType(new Guid("1b661f40-2242-4b44-b9cb-3990ee2b13c0"));
                var tagsDt = GetDataType(new Guid("b6b73142-b9c1-4bf8-a16d-e1c23320b549"));
                var rteDt = GetDataType(new Guid("ca90c950-0aff-4e72-b976-a30b1ac57dad"));
                var textareaDt = GetDataType(new Guid("c6bac0dd-4ab9-45b1-8e30-e4b619ee5da3"));
                var multipleTextstringDt = EnsureDataTypeExists(new DataType(multipleTextstringEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Repeatable Textstrings",
                    EditorUiAlias = MultipleTextStringEditorUiAlias,
                });

                var propertyTextDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Textstring",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = textstringDt.Key,
                            name = textstringDt.Name,
                            propertyEditorAlias = textstringDt.EditorAlias,
                        },
                        useLanguages = true,
                        hideLabel = false,
                    }),
                });

                var propertyBoolStoreDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Boolean - Stores",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = booleanDt.Key,
                            name = booleanDt.Name,
                            propertyEditorAlias = booleanDt.EditorAlias,
                        },
                        useLanguages = false,
                        hideLabel = false,
                    }),
                });

                EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Boolean",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = booleanDt.Key,
                            name = booleanDt.Name,
                            propertyEditorAlias = booleanDt.EditorAlias,
                        },
                        useLanguages = true,
                        hideLabel = false,
                    }),
                });

                var propertyNumericDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Numeric - Stores",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = numericDt.Key,
                            name = numericDt.Name,
                            propertyEditorAlias = numericDt.EditorAlias,
                        },
                        useLanguages = false,
                        hideLabel = false,
                    }),
                });

                var propertyRteDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Richtext Editor",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = rteDt.Key,
                            name = rteDt.Name,
                            propertyEditorAlias = rteDt.EditorAlias,
                        },
                        useLanguages = true,
                        hideLabel = false,
                    }),
                });

                var propertyContentPickerDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Content Picker",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = contentPickerDt.Key,
                            name = contentPickerDt.Name,
                            propertyEditorAlias = contentPickerDt.EditorAlias,
                        },
                        useLanguages = true,
                        hideLabel = false,
                    }),
                });

                var propertyTextareaDt = EnsureDataTypeExists(new DataType(editor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Property Editor - Textarea",
                    EditorUiAlias = EkomPropertyEditorUiAlias,
                    ConfigurationData = ToConfigurationData(new
                    {
                        dataType = new
                        {
                            guid = textareaDt.Key,
                            name = textareaDt.Name,
                            propertyEditorAlias = textareaDt.EditorAlias,
                        },
                        useLanguages = true,
                        hideLabel = false,
                    }),
                });

                var stockDt = EnsureDataTypeExists(new DataType(stockEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Stock Editor",
                    EditorUiAlias = EkomStockEditorUiAlias,
                });
                var cacheDt = EnsureDataTypeExists(new DataType(cacheEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Cache Editor",
                    EditorUiAlias = EkomCacheEditorUiAlias,
                });
                var couponDt = EnsureDataTypeExists(new DataType(couponEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Coupons Editor",
                    EditorUiAlias = "Ekom.PropertyEditorUi.Coupon",
                });
                var currencyDt = EnsureDataTypeExists(new DataType(currencyPicker, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Currency Picker",
                    EditorUiAlias = EkomCurrencyEditorUiAlias,
                });
                var zoneDt = EnsureDataTypeExists(new DataType(zonePicker, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Zone Picker",
                    EditorUiAlias = EkomZoneEditorUiAlias,
                });
                var countryDt = EnsureDataTypeExists(new DataType(countryPicker, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Country Picker",
                    EditorUiAlias = EkomCountryEditorUiAlias,
                });
                var priceDt = EnsureDataTypeExists(new DataType(priceEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Price Editor",
                    EditorUiAlias = EkomPriceEditorUiAlias,
                });
                var rangeDt = EnsureDataTypeExists(new DataType(rangeEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Range Editor",
                    EditorUiAlias = "Ekom.PropertyEditorUi.Range",
                });
                ConfigureEditorUi(rangeDt, "Ekom.PropertyEditorUi.Range");
                var metafieldDt = EnsureDataTypeExists(new DataType(metafieldPicker, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Metafield Picker",
                    EditorUiAlias = "Ekom.PropertyEditorUi.Metafield",
                });
                ConfigureEditorUi(metafieldDt, "Ekom.PropertyEditorUi.Metafield");
                var metavalueDt = EnsureDataTypeExists(new DataType(metavalueEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Metavalue Editor",
                    EditorUiAlias = "Ekom.PropertyEditorUi.Metavalue",
                });
                ConfigureEditorUi(metavalueDt, "Ekom.PropertyEditorUi.Metavalue");

                var multinodeCatalogDt = EnsureDataTypeExists(new DataType(multiNodeEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Catalog Picker",
                    ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
                    {
                        Filter = "ekmProduct, ekmProductVariant, ekmCategory",
                        TreeSource = new MultiNodePickerConfigurationTreeSource()
                        {

                            StartNodeQuery = "$root/ekom/ekmCatalog",
                        }
                    })
                });

                var multinodeProductDt = EnsureDataTypeExists(new DataType(multiNodeEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Product Picker",
                    ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
                    {
                        Filter = "ekmProduct",
                        TreeSource = new MultiNodePickerConfigurationTreeSource()
                        {
                            StartNodeQuery = "$root/ekom/ekmCatalog"
                        }
                    })
                });

                var multinodeCategoryDt = EnsureDataTypeExists(new DataType(multiNodeEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Category Picker",
                    ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
                    {
                        Filter = "ekmCategory",
                        TreeSource = new MultiNodePickerConfigurationTreeSource()
                        {
                            StartNodeQuery = "$root/ekom/ekmCatalog"
                        }
                    })
                });


                var discountTypeDt = EnsureDataTypeExists(new DataType(radioList, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Discount Type",
                    EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList",
                    ConfigurationData = ToConfigurationData(new
                    {
                        items = new[]
                        {
                            "Fixed",
                            "Percentage",
                        },
                    }),
                });
                ConfigureDiscountTypeDataType(discountTypeDt);

                var quantityDiscountModeDt = EnsureDataTypeExists(new DataType(radioList, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Quantity Discount Mode",
                    EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList",
                    ConfigurationData = CreateQuantityDiscountModeConfigurationData(),
                });
                ConfigureQuantityDiscountModeDataType(quantityDiscountModeDt);

                var variantGroupDt = EnsureDataTypeExists(new DataType(multiNodeEditor, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Variant Group Picker",
                    ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
                    {
                        Filter = "ekmProductVariantGroup",
                        TreeSource = new MultiNodePickerConfigurationTreeSource()
                        {
                            StartNodeQuery = "$current",
                        },
                        MaxNumber = 1
                    })
                });

                var shippingMethodDt = EnsureDataTypeExists(new DataType(radioList, _configurationEditorJsonSerializer, ekmDtContainer.Id)
                {
                    Name = "Ekom Shipping Method",
                    EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList",
                    ConfigurationData = ToConfigurationData(new
                    {
                        items = new[]
                        {
                            nameof(ShippingMethods.Pickup),
                            nameof(ShippingMethods.Delivery),
                        },
                    }),
                });
                ConfigureShippingMethodDataType(shippingMethodDt);


                #endregion

                var ekmDocTypeContainer = EnsureContainerExists("Ekom");
                var catalogContainer = EnsureContainerExists("Catalog", 2, ekmDocTypeContainer.Id);
                var compositionsContainer = EnsureContainerExists("Compositions", 2, ekmDocTypeContainer.Id);
                var discountsContainer = EnsureContainerExists("Discounts", 2, ekmDocTypeContainer.Id);
                var ppContainer = EnsureContainerExists("Payment Providers", 2, ekmDocTypeContainer.Id);
                var spContainer = EnsureContainerExists("Shipping Providers", 2, ekmDocTypeContainer.Id);
                var storeContainer = EnsureContainerExists("Store", 2, ekmDocTypeContainer.Id);
                var zoneContainer = EnsureContainerExists("Zones", 2, ekmDocTypeContainer.Id);
                var metafieldContainer = EnsureContainerExists("Metafields", 2, ekmDocTypeContainer.Id);

                #region Compositions

                var baseComposition = EnsureContentTypeExists(
                    new ContentType(_shortStringHelper, compositionsContainer.Id)
                    {
                        Name = "Base Composition",
                        Alias = "ekmBaseComposition",
                        SortOrder = 10,
                        PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                    {
                                        Name = "Title",
                                    },
                                    new PropertyType(_shortStringHelper, propertyRteDt, "description")
                                    {
                                        Name = "Description",
                                    },
                                }))
                            {
                                Alias = "settings",
                                Name = "Settings",
                                Type = PropertyGroupType.Tab
                            },
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyBoolStoreDt, "disable")
                                    {
                                        Name = "Disable",
                                    },
                                }))
                            {
                                Alias = "stores",
                                Name = "Stores",
                                Type = PropertyGroupType.Tab
                            },
                            }),
                    }
                );

                var providerComposition = EnsureContentTypeExists(
                  new ContentType(_shortStringHelper, compositionsContainer.Id)
                  {
                      Name = "Provider Composition",
                      Alias = "ekmProviderComposition",

                      PropertyGroups = new PropertyGroupCollection(
                          new List<PropertyGroup>
                          {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, contentPickerDt, "zone")
                                    {
                                        Name = "Zone",
                                    },
                                    new PropertyType(_shortStringHelper, priceDt, "price")
                                    {
                                        Name = "Price",
                                    },
                                }))
                            {
                                Alias = "settings",
                                Name = "Settings",
                                Type = PropertyGroupType.Tab
                            },
                        }),
                  }
                );

                var rangeComposition = EnsureContentTypeExists(
                    new ContentType(_shortStringHelper, compositionsContainer.Id)
                    {
                        Name = "Range Composition",
                        Alias = "ekmRange",
                        SortOrder = 20,

                        PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, rangeDt, "startOfRange")
                                    {
                                        Name = "Start of Range",
                                        SortOrder = 20
                                    },
                                    new PropertyType(_shortStringHelper, rangeDt, "endOfRange")
                                    {
                                        Name = "End of Range",
                                        SortOrder = 21
                                    },
                                }))
                            {
                                Alias = "settings",
                                Name = "Settings",
                                Type = PropertyGroupType.Tab
                            },
                        }),
                    }
                );

                #endregion

                #region Catalog Document Types

                var productVariantCt = EnsureContentTypeExists(
                    new ContentType(_shortStringHelper, catalogContainer.Id)
                    {
                        Name = "Product Variant",
                        Alias = "ekmProductVariant",
                        Icon = "icon-layers-alt",
                        PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                    {
                                        Name = "Title",
                                        SortOrder = 0
                                    },
                                    new PropertyType(_shortStringHelper, textstringDt, "sku")
                                    {
                                        Name = "SKU",
                                        SortOrder = 1
                                    },
                                    new PropertyType(_shortStringHelper, multipleMediaPickerDt, "images")
                                    {
                                        Name = "Images",
                                        SortOrder = 2
                                    },
                                    new PropertyType(_shortStringHelper, propertyRteDt, "description")
                                    {
                                        Name = "Description",
                                        SortOrder = 3
                                    },
                                    new PropertyType(_shortStringHelper, priceDt, "price")
                                    {
                                        Name = "Price",
                                        SortOrder = 4
                                    },
                                    new PropertyType(_shortStringHelper, priceDt, "ekmDiscountPrice")
                                    {
                                        Name = "Discount Price",
                                        Mandatory = false,
                                        SortOrder = 5
                                    },
                                    new PropertyType(_shortStringHelper, stockDt, "stock")
                                    {
                                        Name = "Stock",
                                        SortOrder = 6
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "enableBackorder")
                                    {
                                        Name = "Enable Backorder",
                                        Description = "If set then the variant can be sold indefinitely",
                                        SortOrder = 7
                                    },
                                    new PropertyType(_shortStringHelper, numericDt, "vat")
                                    {
                                        Name = "VAT",
                                        Description = "%, override store VAT.",
                                        SortOrder = 8
                                    },
                                }))
                            {
                                Alias = "variant",
                                Name = "Variant",
                                Type = PropertyGroupType.Tab
                            }
                        }),
                    }
                );
                ConfigurePropertyDataType(productVariantCt, "description", propertyRteDt);

                var productVariantGroupCt = EnsureContentTypeExists(
                    new ContentType(_shortStringHelper, catalogContainer.Id)
                    {
                        Name = "Product Variant Group",
                        Alias = "ekmProductVariantGroup",
                        Icon = "icon-folder",
                        AllowedContentTypes = new List<ContentTypeSort>
                        {
                            CreateContentTypeSort(productVariantCt, 1),
                        },
                        PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                    {
                                        Name = "Title"
                                    },
                                    new PropertyType(_shortStringHelper, multipleMediaPickerDt, "images")
                                    {
                                        Name = "Images",
                                    },
                                    new PropertyType(_shortStringHelper, textstringDt, "color")
                                    {
                                        Name = "Color",
                                    },
                                }))
                            {
                                 Alias = "variantGroup",
                                Name = "Variant Group",
                            },
                        }),
                    }
                );

                var productCt = EnsureContentTypeExists(
                    new ContentType(_shortStringHelper, catalogContainer.Id)
                    {
                        Name = "Product",
                        Alias = "ekmProduct",
                        Icon = "icon-loupe",
                        AllowedTemplates = productTemplates,
                        AllowedContentTypes = new List<ContentTypeSort>
                        {
                            CreateContentTypeSort(productVariantGroupCt, 1),
                        },
                        PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                                new PropertyGroup(new PropertyTypeCollection(
                                    true,
                                    new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                    {
                                        Name = "Title",
                                        Mandatory  = true
                                    },
                                    new PropertyType(_shortStringHelper, propertyTextDt, "slug")
                                    {
                                        Name = "Slug",
                                        Mandatory  = true
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "updateSlug")
                                    {
                                        Name = "Update Slug",
                                    },
                                    new PropertyType(_shortStringHelper, textstringDt, "sku")
                                    {
                                        Name = "SKU",
                                    },
                                    new PropertyType(_shortStringHelper, propertyTextareaDt, "summary")
                                    {
                                        Name = "Summary",
                                    },
                                    new PropertyType(_shortStringHelper, propertyRteDt, "description")
                                    {
                                        Name = "Description",
                                    },
                                    new PropertyType(_shortStringHelper, multipleMediaPickerDt, "images")
                                    {
                                        Name = "Images",
                                    },
                                    new PropertyType(_shortStringHelper, priceDt, "price")
                                    {
                                        Name = "Price",
                                    },
                                    new PropertyType(_shortStringHelper, priceDt, "ekmDiscountPrice")
                                    {
                                        Name = "Discount Price",
                                        Mandatory = false,
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "disableDiscounts")
                                    {
                                        Name = "Disable Discounts",
                                        Description = "Prevent this product and its variants from receiving or qualifying for discounts.",
                                    },
                                    new PropertyType(_shortStringHelper, stockDt, "stock")
                                    {
                                        Name = "Stock",
                                    },
                                    new PropertyType(_shortStringHelper, propertyNumericDt, "ekmStockBuffer")
                                    {
                                        Name = "Stock Buffer",
                                        Description = "Reduces the available stock by this amount",
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "enableBackorder")
                                    {
                                        Name = "Enable Backorder",
                                        Description = "If set then the product can be sold indefinitely"
                                    },
                                    new PropertyType(_shortStringHelper, numericDt, "vat")
                                    {
                                        Name = "VAT",
                                        Description = "%, override store VAT."
                                    },
                                    new PropertyType(_shortStringHelper, multinodeCategoryDt, "categories")
                                    {
                                        Name = "Product Categories",
                                        Description = "Allows a product to belong to categories other than it's umbraco node parent categories. A single product node can therefore belong to multiple logical category tree hierarchies.",
                                    },
                                    new PropertyType(_shortStringHelper, multinodeProductDt, "relatedProducts")
                                    {
                                        Name = "Related Products",
                                    },
                                    new PropertyType(_shortStringHelper, variantGroupDt, "primaryVariantGroup")
                                    {
                                        Name = "Primary Variant Group",
                                    },
                                    new PropertyType(_shortStringHelper, textstringDt, "searchTags")
                                    {
                                        Name = "Search Tags",
                                    },
                                }))
                            {
                                Alias = "product",
                                Name = "Product",
                                Type = PropertyGroupType.Tab
                            },
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyBoolStoreDt, "disable")
                                    {
                                        Name = "Disable",
                                    },
                                }))
                            {
                                Alias = "stores",
                                Name = "Stores",
                                Type = PropertyGroupType.Tab
                            },
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, metafieldDt, "disable")
                                    {
                                        Name = "Metafields",
                                        Alias = "metafields"
                                    },
                                }))
                            {
                                Name = "Metafields",
                                Alias = "metafields",
                                Type = PropertyGroupType.Tab
                            }
                        })
                    }
                );

                var categoryCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, catalogContainer.Id)
                {
                    Name = "Category",
                    Alias = "ekmCategory",
                    AllowedContentTypes = new List<ContentTypeSort> {
                    CreateContentTypeSort(productCt, 1)
                },
                    Icon = "icon-folder",
                    AllowedTemplates = categoryTemplates,
                    PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                    {
                                        Name = "Title",
                                        Mandatory = true
                                    },
                                    new PropertyType(_shortStringHelper, propertyTextDt, "slug")
                                    {
                                        Name = "Slug",
                                        Mandatory = true
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "updateSlug")
                                    {
                                        Name = "Update Slug",
                                    },
                                    new PropertyType(_shortStringHelper, textstringDt, "sku")
                                    {
                                        Name = "SKU",
                                    },
                                    new PropertyType(_shortStringHelper, propertyRteDt, "description")
                                    {
                                        Name = "Description",
                                    },
                                    new PropertyType(_shortStringHelper, multipleMediaPickerDt, "images")
                                    {
                                        Name = "Images",
                                    },
                                    new PropertyType(_shortStringHelper, booleanDt, "ekmVirtualUrl")
                                    {
                                        Name = "Virtual Url",
                                    },
                                    new PropertyType(_shortStringHelper, propertyNumericDt, "ekmStockBuffer")
                                    {
                                        Name = "Stock Buffer",
                                        Description = "Sets the stock buffer for the category, this value will be applied to all products within the category.",
                                    },
                                }))
                                {
                                    Alias = "category",
                                    Name = "Category",
                                    Type = PropertyGroupType.Tab
                                },
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, propertyBoolStoreDt, "disable")
                                    {
                                        Name = "Disable",
                                    },
                                }))
                            {
                                 Alias = "stores",
                                Name = "Stores",
                                Type = PropertyGroupType.Tab
                            },
                            }),
                });

                if (!categoryCt.AllowedContentTypes.Any(x => x.Alias == categoryCt.Alias))
                {
                    categoryCt.AllowedContentTypes
                        = categoryCt.AllowedContentTypes.Append(
                            CreateContentTypeSort(categoryCt, 1)
                        );

                    SaveContentType(categoryCt);
                }

                ConfigureCatalogCollection(categoryCt, ekmDtContainer.Id);

                var catalogCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, catalogContainer.Id)
                {
                    Name = "Catalog",
                    Alias = "ekmCatalog",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(categoryCt, 1),
                },
                    Icon = "icon-books",
                });

                ConfigureCatalogContentPicker(multinodeCatalogDt, catalogCt, BuildContentTypeFilter(productCt, productVariantCt, categoryCt), originAlias: "Root", queryStepAlias: "NearestDescendantOrSelf");
                ConfigureCatalogContentPicker(multinodeProductDt, catalogCt, BuildContentTypeFilter(productCt));
                ConfigureCatalogContentPicker(multinodeCategoryDt, catalogCt, BuildContentTypeFilter(categoryCt));
                ConfigureVariantGroupContentPicker(variantGroupDt, BuildContentTypeFilter(productVariantGroupCt));
                #endregion

                #region Discounts

                var orderDiscountCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, discountsContainer.Id)
                {
                    Name = "Order Discount",
                    Alias = "ekmOrderDiscount",
                    Icon = "icon-coin-dollar",
                    ContentTypeComposition = new List<IContentTypeComposition>
                    {
                        baseComposition,
                        rangeComposition,
                    },
                    PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                                {
                                new PropertyGroup(new PropertyTypeCollection(
                                    true,
                                    new List<PropertyType>
                                    {
                                        new PropertyType(_shortStringHelper, discountTypeDt, "type")
                                        {
                                            Name = "Type",
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("type"),
                                            Mandatory = true,
                                            SortOrder = 5,
                                        },
                                        new PropertyType(_shortStringHelper, rangeDt, "discount")
                                        {
                                            Name = "Discount",
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("discount"),
                                            Mandatory = true,
                                            SortOrder = 6,
                                        },
                                        new PropertyType(_shortStringHelper, multinodeCatalogDt, "discountItems")
                                        {
                                            Name = "Discount Items",
                                            SortOrder = 7,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("discountItems"),
                                        },
                                        new PropertyType(_shortStringHelper, multinodeCatalogDt, "excludeDiscountItems")
                                        {
                                            Name = "Exclude Discount Items",
                                            SortOrder = 8,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("excludeDiscountItems"),
                                        },
                                        new PropertyType(_shortStringHelper, booleanDt, "stackable")
                                        {
                                            Name = "Stackable",
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("stackable"),
                                            SortOrder = 9,
                                        },
                                        new PropertyType(_shortStringHelper, booleanDt, "globalDiscount")
                                        {
                                            Name = "Global Discount",
                                            SortOrder = 10,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("globalDiscount"),
                                        },
                                        new PropertyType(_shortStringHelper, quantityDiscountModeDt, "quantityDiscountMode")
                                        {
                                            Name = "Quantity Discount Mode",
                                            SortOrder = 11,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("quantityDiscountMode"),
                                        },
                                        new PropertyType(_shortStringHelper, multinodeCatalogDt, "qualifyingItems")
                                        {
                                            Name = "Qualifying Items",
                                            SortOrder = 12,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("qualifyingItems"),
                                        },
                                        new PropertyType(_shortStringHelper, numericDt, "requiredQuantity")
                                        {
                                            Name = "Required Quantity",
                                            SortOrder = 13,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("requiredQuantity"),
                                        },
                                        new PropertyType(_shortStringHelper, numericDt, "rewardQuantity")
                                        {
                                            Name = "Reward Quantity",
                                            SortOrder = 14,
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("rewardQuantity"),
                                        },
                                    }))
                                {
                                    Alias = "settings",
                                    Name = "Settings",
                                    Type = PropertyGroupType.Tab
                                },
                                new PropertyGroup(new PropertyTypeCollection(
                                    true,
                                    new List<PropertyType>
                                    {
                                        new PropertyType(_shortStringHelper, couponDt, "coupons")
                                        {
                                            Name = "Coupons",
                                            Description = OrderDiscountPropertyDescriptions.GetDescription("coupons"),
                                        },
                                    }))
                                {
                                    Alias = "coupons",
                                    Name = "Coupons",
                                    Type = PropertyGroupType.Tab
                                }
                            }
                        ),
                });

                var orderDiscountsCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, discountsContainer.Id)
                {
                    Name = "Order Discounts",
                    Alias = "ekmOrderDiscounts",
                    Icon = "icon-bulleted-list",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(orderDiscountCt, 1),
                },
                });

                var productDiscountCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, discountsContainer.Id)
                {
                    Name = "Product Discount",
                    Alias = "ekmProductDiscount",
                    Icon = "icon-coin-dollar",
                    ContentTypeComposition = new List<IContentTypeComposition>
                    {
                        baseComposition,
                        rangeComposition,
                    },
                    PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                                {
                                new PropertyGroup(new PropertyTypeCollection(
                                    true,
                                    new List<PropertyType>
                                    {
                                        new PropertyType(_shortStringHelper, discountTypeDt, "type")
                                        {
                                            Name = "Type",
                                            Mandatory = true,
                                            SortOrder = 5,
                                        },
                                        new PropertyType(_shortStringHelper, rangeDt, "discount")
                                        {
                                            Name = "Discount",
                                            Mandatory = true,
                                            SortOrder = 6,
                                        },
                                        new PropertyType(_shortStringHelper, multinodeCatalogDt, "discountItems")
                                        {
                                            Name = "Discount Items",
                                            SortOrder = 7,
                                            Description = "Discount is automatically applied to selected items if the other constraints are valid.",
                                        },
                                        new PropertyType(_shortStringHelper, multinodeCatalogDt, "excludeDiscountItems")
                                        {
                                            Name = "Exclude Discount Items",
                                            SortOrder = 8,
                                            Description = "Exclude items from discount items. For example if you select a category in discount items you can exclude a single product here."
                                        },
                                    }))
                                {
                                    Alias = "settings",
                                    Name = "Settings",
                                    Type = PropertyGroupType.Tab
                                }
                            }
                        ),
                });

                var productDiscountsCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, discountsContainer.Id)
                {
                    Name = "Product Discounts",
                    Alias = "ekmProductDiscounts",
                    Icon = "icon-bulleted-list",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(productDiscountCt, 1),
                },
                });

                var discountsCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, discountsContainer.Id)
                {
                    Name = "Discounts",
                    Alias = "ekmDiscounts",
                    Icon = "icon-bills-euro",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(orderDiscountsCt, 1),
                    CreateContentTypeSort(productDiscountsCt, 2),
                },
                });

                #endregion

                #region Payment Providers

                var paymentProviderCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, ppContainer.Id)
                {
                    Name = "Payment Provider",
                    Alias = "ekmPaymentProvider",
                    Icon = "icon-bill",
                    ContentTypeComposition = new List<IContentTypeComposition>
                {
                    baseComposition,
                },
                    PropertyGroups = new PropertyGroupCollection(
                        new List<PropertyGroup>
                        {
                        new PropertyGroup(new PropertyTypeCollection(
                            true,
                            new List<PropertyType>
                            {
                                new PropertyType(_shortStringHelper, textstringDt, "basePaymentProvider")
                                {
                                    Name = "Payment Method",
                                    Description = "By default, the node's name is used to target the payment provider. However, if you want to add the same provider multiple times or use a more descriptive name, you can set it here."
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "configurationKey")
                                {
                                    Name = "Configuration Key",
                                    Description = "You can set the config section key here to be able to have multiple configs for the same provider"
                                },
                                new PropertyType(_shortStringHelper, numericDt, "discount")
                                {
                                    Name = "Discount",
                                },
                                new PropertyType(_shortStringHelper, propertyContentPickerDt, "successUrl")
                                {
                                    Name = "Success Url",
                                    Mandatory = true,
                                },
                                new PropertyType(_shortStringHelper, propertyContentPickerDt, "errorUrl")
                                {
                                    Name = "Error Url",
                                },
                                new PropertyType(_shortStringHelper, propertyContentPickerDt, "cancelUrl")
                                {
                                    Name = "Cancel Url",
                                },
                                new PropertyType(_shortStringHelper, mediaPickerDt, "logo")
                                {
                                    Name = "Logo",
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "currency")
                                {
                                    Name = "Currency"
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "offlinePayment")
                                {
                                    Name = "Offline Payment"
                                },
                            }))
                        {
                            Alias = "settings",
                            Name = "Settings",
                            Type = PropertyGroupType.Tab
                        },
                        }
                    ),
                });
                ConfigurePropertyDataType(paymentProviderCt, "successUrl", propertyContentPickerDt);
                ConfigurePropertyDataType(paymentProviderCt, "errorUrl", propertyContentPickerDt);
                ConfigurePropertyDataType(paymentProviderCt, "cancelUrl", propertyContentPickerDt);

                var paymentProvidersCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, ppContainer.Id)
                {
                    Name = "Payment Providers",
                    Alias = "ekmPaymentProviders",
                    Icon = "icon-bills",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(paymentProviderCt, 1),
                },
                });

                #endregion

                #region Shipping Providers

                var shippingProviderCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, spContainer.Id)
                {
                    Name = "Shipping Provider",
                    Alias = "ekmShippingProvider",
                    Icon = "icon-truck",
                    ContentTypeComposition = new List<IContentTypeComposition>
                    {
                        baseComposition,
                        providerComposition,
                        rangeComposition,
                    },
                    PropertyGroups = new PropertyGroupCollection(
                        new List<PropertyGroup>
                        {
                        new PropertyGroup(new PropertyTypeCollection(
                            true,
                            new List<PropertyType>
                            {

                                new PropertyType(_shortStringHelper, shippingMethodDt, "shippingMethod")
                                {
                                    Name = "Shipping Method",
                                    Mandatory = true
                                }
                            }))
                        {
                            Alias = "settings",
                            Name = "Settings",
                            Type = PropertyGroupType.Tab
                        },
                        }
                    ),
                });
                ConfigurePropertyDataType(shippingProviderCt, "shippingMethod", shippingMethodDt);

                var shippingProvidersCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, spContainer.Id)
                {
                    Name = "Shipping Providers",
                    Alias = "ekmShippingProviders",
                    Icon = "icon-boat-shipping",
                    AllowedContentTypes = new List<ContentTypeSort>
                    {
                        CreateContentTypeSort(shippingProviderCt, 1),
                    },
                });

                #endregion

                #region Stores

                var storeCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, storeContainer.Id)
                {
                    Name = "Store",
                    Alias = "ekmStore",
                    Icon = "icon-store",
                    PropertyGroups = new PropertyGroupCollection(
                        new List<PropertyGroup>
                        {
                        new PropertyGroup(new PropertyTypeCollection(
                            true,
                            new List<PropertyType>
                            {
                                new PropertyType(_shortStringHelper, contentPickerDt, "storeRootNode")
                                {
                                    Name = "Store Root Node",
                                    Mandatory = true,
                                },
                                new PropertyType(_shortStringHelper, numericDt, "vat")
                                {
                                    Name = "Vat",
                                    Mandatory = true,
                                },
                                new PropertyType(_shortStringHelper, multipleTextstringDt, "cultures")
                                {
                                    Name = "Cultures",
                                    Mandatory = true,
                                },
                                new PropertyType(_shortStringHelper, currencyDt, "currency")
                                {
                                    Name = "Currency",
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "vatIncludedInPrice")
                                {
                                    Name = "Vat included in price",
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "orderNumberTemplate")
                                {
                                    Name = "Order Number Template",
                                    Description ="Define how the ordernumber will be created. You can use #orderId# #orderIdPadded#, #storeAlias#, #day#, #month# and #year#, plus any characters you need"
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "orderNumberPrefix")
                                {
                                    Name = "Order Number Prefix",
                                },
                                new PropertyType(_shortStringHelper, propertyTextDt, "urlPrefix")
                                {
                                    Name = "Url Prefix",
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "userBasket")
                                {
                                    Name = "User Basket",
                                    Description = "The store will keep a basket for the user between sessions and store the orderId on the memeber."
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "shareBasketBetweenStores")
                                {
                                    Name = "Share Basket Between Stores",
                                    Description = "This will allow baskets to be shared between stores but be aware that it requires the same currencies to be available cross stores."
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "applyVatOnShipping")
                                {
                                    Name = "Apply Vat On Shipping",
                                },
                            })
                        )
                        {
                            Alias = "store",
                            Name = "Store",
                            Type = PropertyGroupType.Tab
                        }
                        }
                    ),
                });

                var storesCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, storeContainer.Id)
                {
                    Name = "Stores",
                    Alias = "ekmStores",
                    Icon = "icon-store",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(storeCt, 1),
                },
                });

                #endregion

                #region Zones

                var zoneCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, zoneContainer.Id)
                {
                    Name = "Zone",
                    Alias = "ekmZone",
                    Icon = "icon-globe",
                    PropertyGroups = new PropertyGroupCollection(
                        new List<PropertyGroup>
                        {
                        new PropertyGroup(new PropertyTypeCollection(
                            true,
                            new List<PropertyType>
                            {
                                new PropertyType(_shortStringHelper, tagsDt, "zoneSelector")
                                {
                                    Name = "Zone Selector",
                                },
                            })
                        ){
                            Alias = "zones",
                            Name = "Zones",
                            Type = PropertyGroupType.Tab
                        }
                        }
                    )
                });

                var zonesCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, zoneContainer.Id)
                {
                    Name = "Zones",
                    Alias = "ekmZones",
                    Icon = "icon-globe-alt",
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(zoneCt, 1),
                },
                });

                #endregion

                #region Metafields

                var metafieldCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, metafieldContainer.Id)
                {
                    Name = "Metafield",
                    Alias = "ekmMetafield",
                    Icon = "icon-ordered-list",
                    PropertyGroups = new PropertyGroupCollection(
                        new List<PropertyGroup>
                        {
                        new PropertyGroup(new PropertyTypeCollection(
                            true,
                            new List<PropertyType>
                            {
                                new PropertyType(_shortStringHelper, propertyTextDt, "title")
                                {
                                    Name = "Title",
                                    Mandatory = true
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "alias")
                                {
                                    Name = "Alias",
                                    Mandatory = true
                                },
                                new PropertyType(_shortStringHelper, textstringDt, "description")
                                {
                                    Name = "Description",
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "filterable")
                                {
                                    Name = "Filterable",
                                    Description = "When checked, the metafield will be visible in the filter."
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "enableMultipleChoice")
                                {
                                    Name = "Enable Multiple Choice",
                                    Description  = "When checked, the dropdown will be a select multiple / combo box style dropdown."
                                },
                                new PropertyType(_shortStringHelper, metavalueDt, "values")
                                {
                                    Name = "Values",
                                    Description  = "If no values are set then an textstring input is used."
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "required")
                                {
                                    Name = "Required"
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "readOnly")
                                {
                                    Name = "Read Only",
                                    Description = "When checked, the field will be read-only. This is good for metafields that data are for example synced to."
                                },
                                new PropertyType(_shortStringHelper, booleanDt, "allConditionsMustMatch")
                                {
                                    Name = "All Conditions Must Match",
                                    Description = "Enable this option to require all selected values within this filter to match. By default, any value can match (OR logic)."
                                }
                            })
                        ){
                            Alias = "metafield",
                            Name = "Metafield",
                            Type = PropertyGroupType.Tab
                        }
                        }
                    )
                });

                var metafieldsCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, metafieldContainer.Id)
                {
                    Name = "Metafields",
                    Alias = "ekmMetafields",
                    Icon = "icon-ordered-list",
                    AllowedContentTypes = new List<ContentTypeSort>
                    {
                        CreateContentTypeSort(metafieldCt, 1),
                    },
                });

                #endregion

                var ekmCt = EnsureContentTypeExists(new ContentType(_shortStringHelper, ekmDocTypeContainer.Id)
                {
                    Name = "Ekom",
                    Alias = "ekom",
                    AllowedAsRoot = true,
                    PropertyGroups = new PropertyGroupCollection(
                            new List<PropertyGroup>
                            {
                            new PropertyGroup(new PropertyTypeCollection(
                                true,
                                new List<PropertyType>
                                {
                                    new PropertyType(_shortStringHelper, cacheDt, "Cache")
                                    {
                                        Name = "Populate Cache",
                                    }
                                }))
                            {
                                Alias = "ekom",
                                Name = "Ekom",
                                Type= PropertyGroupType.Tab
                            }
                            }),
                    AllowedContentTypes = new List<ContentTypeSort>
                {
                    CreateContentTypeSort(storesCt, 1),
                    CreateContentTypeSort(catalogCt, 2),
                    CreateContentTypeSort(shippingProvidersCt, 3),
                    CreateContentTypeSort(paymentProvidersCt, 4),
                    CreateContentTypeSort(zonesCt, 5),
                    CreateContentTypeSort(discountsCt, 6),
                    CreateContentTypeSort(metafieldsCt, 7),
                },
                    Icon = "icon-box color-green",
                });

                #region Content Nodes

                var ekom = EnsureContentExists("Ekom", "ekom");
                var catalog = EnsureContentExists("Catalog", "ekmCatalog", ekom.Id);
                EnsureContentExists("Shipping Providers", "ekmShippingProviders", ekom.Id);
                EnsureContentExists("Payment Providers", "ekmPaymentProviders", ekom.Id);
                var discounts = EnsureContentExists("Discounts", "ekmDiscounts", ekom.Id);
                EnsureContentExists("Product Discounts", "ekmProductDiscounts", discounts.Id);
                EnsureContentExists("Order Discounts", "ekmOrderDiscounts", discounts.Id);
                EnsureContentExists("Stores", "ekmStores", ekom.Id);
                EnsureContentExists("Zones", "ekmZones", ekom.Id);
                EnsureContentExists("Metafields", "ekmMetafields", ekom.Id);

                #endregion
            }

            EnsureStoreCulturesRequired();
            EnsureDiscountPriceProperties();
            EnsureDisableDiscountsProperty();
            EnsureMigrationDataTypes();
            EnsureCatalogContentPickersConfigured();
            EnsureOrderDiscountQuantityProperties();
            EnsureDiscountAndProviderFolderContentTypes();
            EnsureSkuProductPickerDataType();
            EnsureWarehouseDataTypeAndStoreProperty();
            EnsureWarehouseStockDataTypeAndProductProperties();

            _logger.LogDebug("Done");
        }
#pragma warning disable CA1031 // Should not kill startup
        catch (Exception ex)
#pragma warning restore CA1031 // Do not catch general exception types
        {
            _logger.LogError(ex, "Failed to Initialize EnsureNodesExist");
        }

        return Task.CompletedTask;
    }

    public Task TerminateAsync(bool isRestarting, CancellationToken cancellationToken) => Task.CompletedTask;

    private IEnumerable<ITemplate> GetTemplates()
    {
#if UMBRACO_18
        return _templateService.GetAllAsync(Array.Empty<string>()).GetAwaiter().GetResult();
#else
        return _fileService.GetTemplates();
#endif
    }

    /// <summary>
    /// Gives categories a collection whose first layout is the Ekom Catalog view, so editors land
    /// on it when opening a category. Umbraco's table stays available as the second layout, which
    /// content pickers need because the Catalog view excludes itself from them.
    /// A collection that is already configured on the document type is left as it is.
    /// </summary>
    private void ConfigureCatalogCollection(IContentType categoryContentType, int dataTypeContainerId)
    {
        if (categoryContentType.ListView != null)
        {
            return;
        }

        if (!_propertyEditorCollection.TryGet(Constants.PropertyEditors.Aliases.ListView, out IDataEditor? listViewEditor))
        {
            _logger.LogWarning("Unable to find the Umbraco list view property editor, skipping the Ekom catalog collection.");
            return;
        }

        var collectionDt = EnsureDataTypeExists(new DataType(listViewEditor, _configurationEditorJsonSerializer, dataTypeContainerId)
        {
            Name = "Ekom Catalog Collection",
            EditorUiAlias = "Umb.PropertyEditorUi.Collection",
            ConfigurationData = ToConfigurationData(new
            {
                layouts = new[]
                {
                    new { name = "Catalog", icon = "icon-grid", collectionView = "Ekom.CollectionView.Catalog" },
                    new { name = "Table", icon = "icon-list", collectionView = "Umb.CollectionView.Document.Table" },
                },
                includeProperties = new[]
                {
                    new { alias = "sku", header = "SKU", isSystem = 0 },
                    new { alias = "updateDate", header = "Last edited", isSystem = 1 },
                    new { alias = "creator", header = "Created by", isSystem = 1 },
                    new { alias = "sortOrder", header = "Sort", isSystem = 1 },
                },
                orderBy = "sortOrder",
                orderDirection = "asc",
                pageSize = 50,
                icon = "icon-thumbnail-list",
                showContentFirst = false,
            }),
        });

        categoryContentType.ListView = collectionDt.Key;
        SaveContentType(categoryContentType);
        _logger.LogInformation("Configured the Ekom catalog collection on {ContentTypeAlias}", categoryContentType.Alias);
    }

    private EntityContainer EnsureDataTypeContainerExists()
    {
#if UMBRACO_18
        var ekmContainer = _dataTypeContainerService.GetAsync("Ekom", 1).GetAwaiter().GetResult().FirstOrDefault();
        if (ekmContainer == null)
        {
            var createContainerAttempt = _dataTypeContainerService
                .CreateAsync(Guid.NewGuid(), "Ekom", null, Constants.Security.SuperUserKey)
                .GetAwaiter()
                .GetResult();

            if (!createContainerAttempt.Success || createContainerAttempt.Result == null)
            {
                throw new EnsureNodesException(
                    "Unable to create container, failed creating Ekom Data Types",
                    createContainerAttempt.Exception ?? new InvalidOperationException("Unable to create Ekom data type container."));
            }

            ekmContainer = createContainerAttempt.Result;
            _logger.LogInformation("Created Ekom DataType container");
        }
#else
        var ekmContainer = _dataTypeService.GetContainers("Ekom", 1).FirstOrDefault();
        if (ekmContainer == null)
        {
            var createContainerAttempt = _dataTypeService.CreateContainer(-1, Guid.NewGuid(), "Ekom");
            if (createContainerAttempt.Success)
            {
                ekmContainer = createContainerAttempt.Result.Entity;
                _logger.LogInformation("Created Ekom DataType container");
            }
            else
            {
                throw new EnsureNodesException("Unable to create container, failed creating Ekom Data Types", createContainerAttempt.Exception);
            }
        }
#endif

        return ekmContainer;
    }

    private void EnsureSkuProductPickerDataType()
    {
        if (!_propertyEditorCollection.TryGet("Ekom.SkuProductPicker", out IDataEditor? skuProductPicker)
            || _contentTypeService.Get("ekmProduct") is not { } productContentType)
        {
            return;
        }

        var dataTypeContainer = EnsureDataTypeContainerExists();
        var dataType = EnsureDataTypeExists(new DataType(skuProductPicker, _configurationEditorJsonSerializer, dataTypeContainer.Id)
        {
            Name = "Ekom SKU Product Picker",
            EditorUiAlias = EkomSkuProductPickerEditorUiAlias,
        });

        dataType.ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
        {
            Filter = BuildContentTypeFilter(productContentType),
            TreeSource = new MultiNodePickerConfigurationTreeSource
            {
                ObjectType = "content",
            },
        });

        SaveDataType(dataType);
    }

    private void EnsureStoreCulturesRequired()
    {
        var storeContentType = _contentTypeService.Get("ekmStore");
        var cultures = storeContentType?.PropertyTypes.FirstOrDefault(property => property.Alias == "cultures");
        if (storeContentType == null || cultures == null || cultures.Mandatory)
        {
            return;
        }

        cultures.Mandatory = true;
        SaveContentType(storeContentType);
    }

    private void EnsureWarehouseDataTypeAndStoreProperty()
    {
        if (!_propertyEditorCollection.TryGet("Ekom.Warehouse", out IDataEditor? warehouseEditor)
            || _contentTypeService.Get("ekmStore") is not { } storeContentType)
        {
            return;
        }

        var dataTypeContainer = EnsureDataTypeContainerExists();
        var warehouseDataType = EnsureDataTypeExists(new DataType(warehouseEditor, _configurationEditorJsonSerializer, dataTypeContainer.Id)
        {
            Name = "Ekom Warehouse Editor",
            EditorUiAlias = EkomWarehouseEditorUiAlias,
        });

        if (storeContentType.PropertyTypes.Any(property => property.Alias == "warehouses"))
        {
            return;
        }

        storeContentType.AddPropertyType(new PropertyType(_shortStringHelper, warehouseDataType, "warehouses")
        {
            Name = "Warehouses",
        }, "store");
        SaveContentType(storeContentType);
    }

    private void EnsureWarehouseStockDataTypeAndProductProperties()
    {
        if (!_propertyEditorCollection.TryGet("Ekom.WarehouseStock", out IDataEditor? warehouseStockEditor))
        {
            return;
        }

        IDataType? stockBufferDataType = GetDataType("Ekom Property Editor - Numeric - Stores");
        if (stockBufferDataType == null)
        {
            return;
        }

        var dataTypeContainer = EnsureDataTypeContainerExists();
        var warehouseStockDataType = EnsureDataTypeExists(new DataType(warehouseStockEditor, _configurationEditorJsonSerializer, dataTypeContainer.Id)
        {
            Name = "Ekom Warehouse Stock Editor",
            EditorUiAlias = EkomWarehouseStockEditorUiAlias,
        });

        EnsureWarehouseStockProperties("ekmProduct", "product", stockBufferDataType, warehouseStockDataType);
        EnsureWarehouseStockProperties("ekmProductVariant", "variant", stockBufferDataType, warehouseStockDataType);
    }

    private void EnsureWarehouseStockProperties(
        string contentTypeAlias,
        string groupAlias,
        IDataType stockBufferDataType,
        IDataType warehouseStockDataType)
    {
        if (_contentTypeService.Get(contentTypeAlias) is not { } contentType)
        {
            return;
        }

        IPropertyType? stockProperty = contentType.PropertyTypes.FirstOrDefault(property => property.Alias == "stock");
        if (stockProperty == null)
        {
            return;
        }

        IPropertyType? stockBufferProperty = contentType.PropertyTypes.FirstOrDefault(property => property.Alias == "ekmStockBuffer");
        if (stockBufferProperty == null)
        {
            stockBufferProperty = new PropertyType(_shortStringHelper, stockBufferDataType, "ekmStockBuffer")
            {
                Name = "Stock Buffer",
                Description = "Reduces the available stock by this amount",
            };
            contentType.AddPropertyType(stockBufferProperty, groupAlias);
        }

        IPropertyType? warehouseStockProperty = contentType.PropertyTypes.FirstOrDefault(property => property.Alias == "warehouseStock");
        if (warehouseStockProperty == null)
        {
            warehouseStockProperty = new PropertyType(_shortStringHelper, warehouseStockDataType, "warehouseStock")
            {
                Name = "Warehouse Stock",
                Description = "Display-only stock balances for the product SKU",
            };
            contentType.AddPropertyType(warehouseStockProperty, groupAlias);
        }

        var group = contentType.PropertyGroups.FirstOrDefault(propertyGroup => propertyGroup.Alias == groupAlias);
        if (group == null)
        {
            return;
        }

        var properties = group.PropertyTypes
            .OrderBy(property => property.SortOrder)
            .Where(property => property.Alias is not ("ekmStockBuffer" or "warehouseStock"))
            .ToList();
        int stockIndex = properties.FindIndex(property => property.Alias == "stock");
        properties.Insert(stockIndex + 1, stockBufferProperty);
        properties.Insert(stockIndex + 2, warehouseStockProperty);

        for (int index = 0; index < properties.Count; index++)
        {
            properties[index].SortOrder = index;
        }

        SaveContentType(contentType);
    }

    private void EnsureDiscountPriceProperties()
    {
        foreach (var alias in new[] { "ekmProduct", "ekmProductVariant" })
        {
            var contentType = _contentTypeService.Get(alias);
            if (contentType == null || contentType.CompositionPropertyTypes.Any(x =>
                x.Alias.Equals("ekmDiscountPrice", StringComparison.OrdinalIgnoreCase)))
            {
                continue;
            }

            var group = contentType.PropertyGroups.FirstOrDefault(x =>
                x.PropertyTypes.Any(p => p.Alias == "price"));
            var price = group?.PropertyTypes.FirstOrDefault(x => x.Alias == "price");
            if (group == null || price == null || price.PropertyEditorAlias != "Ekom.Price")
            {
                _logger.LogWarning("Cannot add Discount Price to {Alias} because a direct Ekom Price property group is missing.", alias);
                continue;
            }

            var discountPrice = new PropertyType(_shortStringHelper, price.PropertyEditorAlias, price.ValueStorageType, "ekmDiscountPrice")
            {
                Name = "Discount Price",
                DataTypeId = price.DataTypeId,
                Variations = price.Variations,
                Mandatory = false,
                SortOrder = price.SortOrder + 1,
            };

            // Make room after Price without changing other groups or their relative ordering.
            var sortOrder = discountPrice.SortOrder;
            foreach (var property in group.PropertyTypes.OrderBy(x => x.SortOrder).SkipWhile(x => x != price).Skip(1))
            {
                property.SortOrder = Math.Max(property.SortOrder, ++sortOrder);
                sortOrder = property.SortOrder;
            }

            group.PropertyTypes.Add(discountPrice);
            SaveContentType(contentType);
            _logger.LogInformation("Added Discount Price to content type {Alias}", alias);
        }
    }

    private void EnsureDisableDiscountsProperty()
    {
        var contentType = _contentTypeService.Get("ekmProduct");
        var booleanDataType = GetDataType(new Guid("92897bc6-a5f3-4ffe-ae27-f2e7e33dda49"));
        if (contentType == null
            || booleanDataType == null
            || contentType.CompositionPropertyTypes.Any(x =>
                x.Alias.Equals("disableDiscounts", StringComparison.OrdinalIgnoreCase)))
        {
            return;
        }

        contentType.AddPropertyType(new PropertyType(_shortStringHelper, booleanDataType, "disableDiscounts")
        {
            Name = "Disable Discounts",
            Description = "Prevent this product and its variants from receiving or qualifying for discounts.",
        }, "product");
        SaveContentType(contentType);
        _logger.LogInformation("Added Disable Discounts to content type ekmProduct");
    }

    private static bool UpdateOrderDiscountPropertyDescriptions(IContentType contentType)
    {
        var hasChanges = false;
        foreach (var property in contentType.PropertyTypes)
        {
            if (!OrderDiscountPropertyDescriptions.ShouldUpdate(property.Alias, property.Description))
            {
                continue;
            }

            property.Description = OrderDiscountPropertyDescriptions.GetDescription(property.Alias);
            hasChanges = true;
        }

        return hasChanges;
    }

    private void EnsureOrderDiscountQuantityProperties()
    {
        var contentType = _contentTypeService.Get("ekmOrderDiscount");
        var hasChanges = contentType != null && UpdateOrderDiscountPropertyDescriptions(contentType);
        var catalogDataType = GetCatalogPickerDataType();
        var numericDataType = GetDataType(new Guid("2e6d3631-066e-44b8-aec4-96f09099b2b5"));
        var hasRadioList = _propertyEditorCollection.TryGet("Umbraco.RadioButtonList", out IDataEditor? radioList);
        var missingDependencies = new List<string>();

        if (contentType == null)
        {
            missingDependencies.Add("ekmOrderDiscount content type");
        }
        if (catalogDataType == null)
        {
            missingDependencies.Add("Ekom Catalog Picker data type");
        }
        if (numericDataType == null)
        {
            missingDependencies.Add("Numeric data type");
        }
        if (!hasRadioList)
        {
            missingDependencies.Add("Umbraco.RadioButtonList property editor");
        }
        var group = contentType?.PropertyGroups.FirstOrDefault(x => x.Alias == "settings");
        if (group == null)
        {
            missingDependencies.Add("settings property group");
        }

        if (missingDependencies.Count > 0)
        {
            _logger.LogWarning(
                "Cannot add order discount quantity properties because dependencies are missing: {MissingDependencies}",
                string.Join(", ", missingDependencies));
            if (hasChanges)
            {
                SaveContentType(contentType!);
            }
            return;
        }

        var orderDiscountContentType = contentType!;
        var requiredCatalogDataType = catalogDataType!;
        var requiredNumericDataType = numericDataType!;

        if (!HasProperty("quantityDiscountMode"))
        {
            var quantityModeDataType = EnsureDataTypeExists(new DataType(
                radioList!,
                _configurationEditorJsonSerializer,
                EnsureDataTypeContainerExists().Id)
            {
                Name = "Ekom Quantity Discount Mode",
                EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList",
                ConfigurationData = CreateQuantityDiscountModeConfigurationData(),
            });
            ConfigureQuantityDiscountModeDataType(quantityModeDataType);
            AddProperty("quantityDiscountMode", "Quantity Discount Mode", quantityModeDataType, 11);
        }
        AddProperty("qualifyingItems", "Qualifying Items", requiredCatalogDataType, 12);
        AddProperty("requiredQuantity", "Required Quantity", requiredNumericDataType, 13);
        AddProperty("rewardQuantity", "Reward Quantity", requiredNumericDataType, 14);

        if (hasChanges)
        {
            SaveContentType(orderDiscountContentType);
        }

        bool HasProperty(string alias)
            => orderDiscountContentType.CompositionPropertyTypes.Any(x => x.Alias.Equals(alias, StringComparison.OrdinalIgnoreCase));

        void AddProperty(string alias, string name, IDataType dataType, int sortOrder)
        {
            if (HasProperty(alias))
            {
                return;
            }

            orderDiscountContentType.AddPropertyType(new PropertyType(_shortStringHelper, dataType, alias)
            {
                Name = name,
                Description = OrderDiscountPropertyDescriptions.GetDescription(alias),
                SortOrder = sortOrder,
            }, "settings");
            hasChanges = true;
        }
    }

    private void EnsureDiscountAndProviderFolderContentTypes()
    {
        var disableDataType = GetDataType("Ekom Property Editor - Boolean - Stores");
        if (disableDataType == null)
        {
            _logger.LogWarning("Cannot create Ekom provider and discount folder document types because the store Disable data type is missing.");
            return;
        }

        var ekomContainer = EnsureContainerExists("Ekom");
        var discountsContainer = EnsureContainerExists("Discounts", 2, ekomContainer.Id);
        var paymentProvidersContainer = EnsureContainerExists("Payment Providers", 2, ekomContainer.Id);
        var shippingProvidersContainer = EnsureContainerExists("Shipping Providers", 2, ekomContainer.Id);

        EnsureFolderContentType("Order Discounts Folder", "ekmOrderDiscountsFolder", discountsContainer.Id, "ekmOrderDiscounts", "ekmOrderDiscount", disableDataType);
        EnsureFolderContentType("Product Discounts Folder", "ekmProductDiscountsFolder", discountsContainer.Id, "ekmProductDiscounts", "ekmProductDiscount", disableDataType);
        EnsureFolderContentType("Payment Providers Folder", "ekmPaymentProvidersFolder", paymentProvidersContainer.Id, "ekmPaymentProviders", "ekmPaymentProvider", disableDataType);
        EnsureFolderContentType("Shipping Providers Folder", "ekmShippingProvidersFolder", shippingProvidersContainer.Id, "ekmShippingProviders", "ekmShippingProvider", disableDataType);
    }

    private void EnsureFolderContentType(
        string name,
        string folderAlias,
        int containerId,
        string parentAlias,
        string childAlias,
        IDataType disableDataType)
    {
        var parentContentType = _contentTypeService.Get(parentAlias);
        var childContentType = _contentTypeService.Get(childAlias);

        if (parentContentType == null || childContentType == null)
        {
            _logger.LogWarning("Cannot create Ekom folder document type {FolderAlias} because {ParentAlias} or {ChildAlias} is missing.", folderAlias, parentAlias, childAlias);
            return;
        }

        var folderContentType = EnsureContentTypeExists(new ContentType(_shortStringHelper, containerId)
        {
            Name = name,
            Alias = folderAlias,
            Icon = "icon-folder",
            AllowedContentTypes = new List<ContentTypeSort>
            {
                CreateContentTypeSort(childContentType, 1),
            },
            PropertyGroups = new PropertyGroupCollection(
                new List<PropertyGroup>
                {
                    new PropertyGroup(new PropertyTypeCollection(
                        true,
                        new List<PropertyType>
                        {
                            new PropertyType(_shortStringHelper, disableDataType, "disable")
                            {
                                Name = "Disable",
                            },
                        }))
                    {
                        Alias = "stores",
                        Name = "Stores",
                        Type = PropertyGroupType.Tab,
                    },
                }),
        });

        EnsureAllowedContentType(parentContentType, folderContentType);
        EnsureAllowedContentType(folderContentType, childContentType);
    }

    private void EnsureAllowedContentType(IContentType parentContentType, IContentType childContentType)
    {
        if (parentContentType.AllowedContentTypes.Any(x => x.Alias == childContentType.Alias))
        {
            return;
        }

        var sortOrder = parentContentType.AllowedContentTypes.Any()
            ? parentContentType.AllowedContentTypes.Max(x => x.SortOrder) + 1
            : 1;

        parentContentType.AllowedContentTypes = parentContentType.AllowedContentTypes.Append(
            CreateContentTypeSort(childContentType, sortOrder));
        SaveContentType(parentContentType);
    }

    private IDataType GetDataType(Guid key)
    {
        return _dataTypeService.GetAsync(key).GetAwaiter().GetResult()
            ?? throw new EnsureNodesException($"Unable to find data type {key}, failed creating Ekom nodes.");
    }

    private IDataType? GetDataType(string name)
    {
#if UMBRACO_18
        return _dataTypeService.GetAsync(name).GetAwaiter().GetResult();
#else
        return _dataTypeService.GetDataType(name);
#endif
    }

    private void EnsureMigrationDataTypes()
    {
        EnsureBooleanStoreDataType();
        EnsureCatalogPickerDataType();
    }

    private void EnsureBooleanStoreDataType()
    {
        if (GetDataType("Ekom Property Editor - Boolean - Stores") != null)
        {
            return;
        }

        if (!_propertyEditorCollection.TryGet("Ekom.Property", out IDataEditor? propertyEditor))
        {
            _logger.LogWarning("Cannot create Ekom Property Editor - Boolean - Stores because the Ekom.Property property editor is missing.");
            return;
        }

        var booleanDataType = GetDataType(new Guid("92897bc6-a5f3-4ffe-ae27-f2e7e33dda49"));
        EnsureDataTypeExists(new DataType(propertyEditor, _configurationEditorJsonSerializer, EnsureDataTypeContainerExists().Id)
        {
            Name = "Ekom Property Editor - Boolean - Stores",
            EditorUiAlias = EkomPropertyEditorUiAlias,
            ConfigurationData = ToConfigurationData(new
            {
                dataType = new
                {
                    guid = booleanDataType.Key,
                    name = booleanDataType.Name,
                    propertyEditorAlias = booleanDataType.EditorAlias,
                },
                useLanguages = false,
                hideLabel = false,
            }),
        });
    }

    private void EnsureCatalogPickerDataType()
    {
        if (GetCatalogPickerDataType() != null)
        {
            return;
        }

        if (!_propertyEditorCollection.TryGet("Umbraco.MultiNodeTreePicker", out IDataEditor? multiNodeEditor))
        {
            _logger.LogWarning("Cannot create Ekom Catalog Picker because the Umbraco.MultiNodeTreePicker property editor is missing.");
            return;
        }

        EnsureDataTypeExists(new DataType(multiNodeEditor, _configurationEditorJsonSerializer, EnsureDataTypeContainerExists().Id)
        {
            Name = "Ekom Catalog Picker",
            ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
            {
                Filter = "ekmProduct, ekmProductVariant, ekmCategory",
                TreeSource = new MultiNodePickerConfigurationTreeSource
                {
                    StartNodeQuery = "$root/ekom/ekmCatalog",
                },
            }),
        });
    }

    private IDataType? GetCatalogPickerDataType()
        => GetDataType("Ekom Catalog Picker")
            ?? GetDataType("Ekom - Catalog Picker");

    private void SaveDataType(IDataType dataType)
    {
#if UMBRACO_18
        var attempt = dataType.HasIdentity
            ? _dataTypeService.UpdateAsync(dataType, Constants.Security.SuperUserKey).GetAwaiter().GetResult()
            : _dataTypeService.CreateAsync(dataType, Constants.Security.SuperUserKey).GetAwaiter().GetResult();

        if (!attempt.Success)
        {
            throw new EnsureNodesException(
                $"Unable to save data type {dataType.Name}, failed creating Ekom nodes.",
                attempt.Exception ?? new InvalidOperationException($"Unable to save data type {dataType.Name}."));
        }
#else
        _dataTypeService.Save(dataType);
#endif
    }

    private void SaveContentType(IContentType contentType)
    {
#if UMBRACO_18
        var attempt = contentType.HasIdentity
            ? _contentTypeService.UpdateAsync(contentType, Constants.Security.SuperUserKey).GetAwaiter().GetResult()
            : _contentTypeService.CreateAsync(contentType, Constants.Security.SuperUserKey).GetAwaiter().GetResult();

        if (!attempt.Success)
        {
            throw new EnsureNodesException(
                $"Unable to save content type {contentType.Name}, failed creating Ekom nodes.",
                attempt.Exception ?? new InvalidOperationException($"Unable to save content type {contentType.Name}."));
        }
#else
        _contentTypeService.Save(contentType);
#endif
    }

    private static ContentTypeSort CreateContentTypeSort(IContentType contentType, int sortOrder)
    {
        return new ContentTypeSort(contentType.Key, sortOrder, contentType.Alias);
    }

    private static string BuildContentTypeFilter(params IContentType[] contentTypes)
    {
        return string.Join(",", contentTypes.Select(contentType => contentType.Key));
    }

    private void ConfigureCatalogContentPicker(
        IDataType dataType,
        IContentType catalogContentType,
        string allowedContentTypeFilter,
        int maxNumber = 0,
        string originAlias = "Current",
        string queryStepAlias = "NearestAncestorOrSelf")
    {
        dataType.EditorUiAlias = ContentPickerEditorUiAlias;
        dataType.ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
        {
            Filter = allowedContentTypeFilter,
            MaxNumber = maxNumber,
            TreeSource = new MultiNodePickerConfigurationTreeSource
            {
                ObjectType = "content",
                DynamicRoot = new DynamicRoot
                {
                    OriginAlias = originAlias,
                    QuerySteps = new[]
                    {
                        new QueryStep
                        {
                            Alias = queryStepAlias,
                            AnyOfDocTypeKeys = new[]
                            {
                                catalogContentType.Key,
                            },
                        },
                    },
                },
            },
        });

        SaveDataType(dataType);
    }

    private void ConfigureVariantGroupContentPicker(IDataType dataType, string variantGroupContentTypeFilter)
    {
        dataType.EditorUiAlias = ContentPickerEditorUiAlias;
        dataType.ConfigurationData = ToConfigurationData(new MultiNodePickerConfiguration
        {
            Filter = variantGroupContentTypeFilter,
            MaxNumber = 1,
            TreeSource = new MultiNodePickerConfigurationTreeSource
            {
                ObjectType = "content",
                DynamicRoot = new DynamicRoot
                {
                    OriginAlias = "Current",
                },
            },
        });

        SaveDataType(dataType);
    }

    private void ConfigureDiscountTypeDataType(IDataType dataType)
    {
        dataType.EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList";
        dataType.ConfigurationData = ToConfigurationData(new
        {
            items = new[]
            {
                "Fixed",
                "Percentage",
            },
        });

        SaveDataType(dataType);
    }

    private void ConfigureQuantityDiscountModeDataType(IDataType dataType)
    {
        dataType.EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList";
        dataType.ConfigurationData = CreateQuantityDiscountModeConfigurationData();
        SaveDataType(dataType);
    }

    private static Dictionary<string, object> CreateQuantityDiscountModeConfigurationData()
        => ToConfigurationData(new
        {
            items = new[]
            {
                nameof(OrderDiscountQuantityMode.None),
                nameof(OrderDiscountQuantityMode.Threshold),
                nameof(OrderDiscountQuantityMode.Repeating),
            },
        });

    private void ConfigureShippingMethodDataType(IDataType dataType)
    {
        dataType.EditorUiAlias = "Umb.PropertyEditorUi.RadioButtonList";
        dataType.ConfigurationData = ToConfigurationData(new
        {
            items = new[]
            {
                nameof(ShippingMethods.Pickup),
                nameof(ShippingMethods.Delivery),
            },
        });

        SaveDataType(dataType);
    }

    private void ConfigureEditorUi(IDataType dataType, string editorUiAlias)
    {
        dataType.EditorUiAlias = editorUiAlias;
        SaveDataType(dataType);
    }

    /// <summary>
    /// Editor UI for each Ekom property editor. Umbraco 13 had no editor UI alias, so data types
    /// upgraded from it have none that the backoffice can resolve until one is set here.
    /// </summary>
    private static readonly Dictionary<string, string> EkomEditorUiAliases = new(StringComparer.OrdinalIgnoreCase)
    {
        ["Ekom.Cache"] = EkomCacheEditorUiAlias,
        ["Ekom.Country"] = EkomCountryEditorUiAlias,
        ["Ekom.Coupon"] = "Ekom.PropertyEditorUi.Coupon",
        ["Ekom.Currency"] = EkomCurrencyEditorUiAlias,
        ["Ekom.Metafield"] = "Ekom.PropertyEditorUi.Metafield",
        ["Ekom.Metavalue"] = "Ekom.PropertyEditorUi.Metavalue",
        ["Ekom.Price"] = EkomPriceEditorUiAlias,
        ["Ekom.Property"] = EkomPropertyEditorUiAlias,
        ["Ekom.Range"] = "Ekom.PropertyEditorUi.Range",
        ["Ekom.SkuProductPicker"] = EkomSkuProductPickerEditorUiAlias,
        ["Ekom.Stock"] = EkomStockEditorUiAlias,
        ["Ekom.Warehouse"] = EkomWarehouseEditorUiAlias,
        ["Ekom.WarehouseStock"] = EkomWarehouseStockEditorUiAlias,
        ["Ekom.Zone"] = EkomZoneEditorUiAlias,
    };

    /// <summary>
    /// Sets the editor UI on every data type that uses an Ekom property editor, whatever the data
    /// type is called. Matching on the editor rather than the name also covers data types a site
    /// created or renamed itself.
    /// </summary>
    private void ConfigureExistingEkomEditorUis()
    {
        var repeatableTextstrings = GetDataType("Ekom Repeatable Textstrings");
        if (repeatableTextstrings != null && repeatableTextstrings.EditorUiAlias != MultipleTextStringEditorUiAlias)
        {
            ConfigureEditorUi(repeatableTextstrings, MultipleTextStringEditorUiAlias);
        }

        foreach (var dataType in _dataTypeService.GetAllAsync().GetAwaiter().GetResult())
        {
            if (!EkomEditorUiAliases.TryGetValue(dataType.EditorAlias, out var editorUiAlias)
                || dataType.EditorUiAlias == editorUiAlias)
            {
                continue;
            }

            _logger.LogInformation(
                "Setting editor UI {EditorUiAlias} on data type {Name}, was {PreviousEditorUiAlias}",
                editorUiAlias,
                dataType.Name,
                dataType.EditorUiAlias);
            ConfigureEditorUi(dataType, editorUiAlias);
        }
    }

    /// <summary>
    /// Moves the Ekom content pickers of an upgraded site to the configuration Umbraco 14 and later
    /// understand. Umbraco 13 pickers started from an XPath query and filtered on document type
    /// aliases; both are ignored now, which leaves the picker without a start node or filter.
    /// Pickers that already have a start node and a key based filter are left as they are.
    /// </summary>
    private void EnsureCatalogContentPickersConfigured()
    {
        var catalogCt = _contentTypeService.Get("ekmCatalog");
        var categoryCt = _contentTypeService.Get("ekmCategory");
        var productCt = _contentTypeService.Get("ekmProduct");
        var variantCt = _contentTypeService.Get("ekmProductVariant");
        var variantGroupCt = _contentTypeService.Get("ekmProductVariantGroup");

        if (catalogCt != null && categoryCt != null && productCt != null)
        {
            if (variantCt != null && GetLegacyPicker(GetCatalogPickerDataType()) is { } catalogPicker)
            {
                ConfigureCatalogContentPicker(catalogPicker, catalogCt, BuildContentTypeFilter(productCt, variantCt, categoryCt), originAlias: "Root", queryStepAlias: "NearestDescendantOrSelf");
            }

            if (GetLegacyPicker(GetDataType("Ekom Product Picker")) is { } productPicker)
            {
                ConfigureCatalogContentPicker(productPicker, catalogCt, BuildContentTypeFilter(productCt));
            }

            if (GetLegacyPicker(GetDataType("Ekom Category Picker")) is { } categoryPicker)
            {
                ConfigureCatalogContentPicker(categoryPicker, catalogCt, BuildContentTypeFilter(categoryCt));
            }
        }

        if (variantGroupCt != null && GetLegacyPicker(GetDataType("Ekom Variant Group Picker")) is { } variantGroupPicker)
        {
            ConfigureVariantGroupContentPicker(variantGroupPicker, BuildContentTypeFilter(variantGroupCt));
        }
    }

    private IDataType? GetLegacyPicker(IDataType? dataType)
    {
        if (dataType == null || !HasLegacyPickerConfiguration(dataType.ConfigurationData))
        {
            return null;
        }

        _logger.LogInformation("Updating content picker {Name} from its Umbraco 13 configuration", dataType.Name);
        return dataType;
    }

    /// <summary>
    /// True when a content picker still carries Umbraco 13 settings: an XPath start node query,
    /// no start node at all, or a filter of document type aliases instead of keys.
    /// </summary>
    internal static bool HasLegacyPickerConfiguration(IDictionary<string, object> configuration)
    {
        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(JsonSerializer.Serialize(configuration, ConfigurationSerializerOptions));
        }
        catch (Exception ex) when (ex is JsonException or NotSupportedException)
        {
            return false;
        }

        using (document)
        {
            var root = document.RootElement;

            if (root.TryGetProperty("filter", out var filter) && filter.ValueKind == JsonValueKind.String)
            {
                var entries = (filter.GetString() ?? string.Empty).Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
                if (entries.Any(entry => !Guid.TryParse(entry, out _)))
                {
                    return true;
                }
            }

            if (!root.TryGetProperty("startNode", out var startNode) || startNode.ValueKind != JsonValueKind.Object)
            {
                return true;
            }

            if (startNode.TryGetProperty("query", out var query)
                && query.ValueKind == JsonValueKind.String
                && !string.IsNullOrWhiteSpace(query.GetString()))
            {
                return true;
            }

            return !HasValue(startNode, "id") && !HasValue(startNode, "dynamicRoot");
        }

        static bool HasValue(JsonElement element, string propertyName)
            => element.TryGetProperty(propertyName, out var value)
                && value.ValueKind is not (JsonValueKind.Null or JsonValueKind.Undefined)
                && !(value.ValueKind == JsonValueKind.String && string.IsNullOrWhiteSpace(value.GetString()));
    }

    private void ConfigurePropertyDataType(IContentType contentType, string propertyAlias, IDataType dataType)
    {
        var propertyType = contentType.PropertyTypes.FirstOrDefault(property => property.Alias == propertyAlias);

        if (propertyType == null || propertyType.DataTypeId == dataType.Id)
        {
            return;
        }

        propertyType.DataTypeId = dataType.Id;
        SaveContentType(contentType);
    }

    private static Dictionary<string, object> ToConfigurationData<TConfiguration>(TConfiguration configuration)
    {
        var json = JsonSerializer.Serialize(configuration, ConfigurationSerializerOptions);
        return JsonSerializer.Deserialize<Dictionary<string, object>>(json) ?? new Dictionary<string, object>();
    }

    private IDataType EnsureDataTypeExists(DataType dt)
    {
        var textDt = GetDataType(dt.Name);

        if (textDt == null)
        {
            textDt = dt;
            SaveDataType(textDt);
            _logger.LogInformation(
                "Created Data Type {Name}, editor alias {EditorAlias}",
                dt.Name,
                dt.EditorAlias
            );
        }
        else if (!string.IsNullOrWhiteSpace(dt.EditorUiAlias) && textDt.EditorUiAlias != dt.EditorUiAlias)
        {
            textDt.EditorUiAlias = dt.EditorUiAlias;
            SaveDataType(textDt);
            _logger.LogInformation(
                "Updated Data Type {Name}, editor UI alias {EditorUiAlias}",
                dt.Name,
                dt.EditorUiAlias
            );
        }

        return textDt;
    }

    private EntityContainer EnsureContainerExists(string name, int level = 1, int parentId = -1)
    {
        var ekmContainer = _contentTypeService.GetContainers(name, level).FirstOrDefault(x => x.ParentId == parentId);
        if (ekmContainer == null)
        {
            var createContainerAttempt = _contentTypeService.CreateContainer(parentId, Guid.NewGuid(), name);
            if (createContainerAttempt.Success)
            {
                ekmContainer = createContainerAttempt.Result.Entity;
                _logger.LogInformation("Created doc type container {Name}", name);
            }
            else
            {
                throw new EnsureNodesException("Unable to create container, failed creating Ekom nodes", createContainerAttempt.Exception);
            }
        }

        return ekmContainer;
    }

    private IContentType EnsureContentTypeExists(ContentType contentType)
    {
        var ekmContentType = _contentTypeService.Get(contentType.Alias);

        if (ekmContentType == null)
        {
            if (contentType.Alias == "ekmProduct")
            {
                // Product properties otherwise share the default sort order.
                var sortOrder = 0;
                foreach (var property in contentType.PropertyGroups.Single(x => x.Alias == "product").PropertyTypes)
                {
                    property.SortOrder = sortOrder++;
                }
            }

            ekmContentType = contentType;
            SaveContentType(ekmContentType);
            _logger.LogInformation(
                "Created content type {Name}, alias {Alias}",
                contentType.Name,
                contentType.Alias);
        }

        return ekmContentType;
    }

    private IContent EnsureContentExists(string name, string documentTypeAlias, int parentId = -1)
    {
        // ToDo: check for existence if we ever end up creating more content nodes

        var content = _contentService.Create(name, parentId, documentTypeAlias);

        OperationResult res;
        using (_contextFactory.EnsureUmbracoContext())
        {
            res = _contentService.Save(content);
        }

        if (res.Success)
        {
            _logger.LogInformation(
                "Created content {Name}, alias {DocumentTypeAlias}",
                name,
                documentTypeAlias);

            return content;
        }
        else
        {
            throw new EnsureNodesException($"Unable to SaveAndPublish {name} content with doc type {documentTypeAlias} and parent {parentId}");
        }
    }

    public void Terminate()
    {
    }
}
