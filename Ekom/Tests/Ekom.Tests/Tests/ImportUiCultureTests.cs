using Ekom.Models.Import;
using Ekom.Umb.Services;
using Ekom.Utilities;
using Microsoft.Extensions.Logging.Abstractions;
using Moq;
using System.Globalization;
using Umbraco.Cms.Core.Web;
using Xunit;

namespace Ekom.Tests.Tests;

[Collection("Reservations")]
public class ImportUiCultureTests
{
    [Theory]
    [InlineData("")]
    [InlineData("is-IS")]
    [InlineData("de-DE")]
    public async Task ScopePreservesFormattingAndExistingLanguagesAcrossAwait(string language)
    {
        var originalUi = CultureInfo.CurrentUICulture;
        var originalFormatting = CultureInfo.CurrentCulture;
        var defaultUi = CultureInfo.DefaultThreadCurrentUICulture;
        var defaultFormatting = CultureInfo.DefaultThreadCurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo(language);
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("is-IS");
            var formatted = 1234.56m.ToString();
            using (new ImportUiCultureScope())
            {
                await Task.Yield();
                Assert.Equal(language.Length == 0 ? "en-US" : language, CultureInfo.CurrentUICulture.Name);
                Assert.Equal("is-IS", CultureInfo.CurrentCulture.Name);
                Assert.Equal(formatted, 1234.56m.ToString());
                Assert.Same(defaultUi, CultureInfo.DefaultThreadCurrentUICulture);
                Assert.Same(defaultFormatting, CultureInfo.DefaultThreadCurrentCulture);
            }
            Assert.Equal(language, CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUi;
            CultureInfo.CurrentCulture = originalFormatting;
        }
    }

    [Fact]
    public void NestedScopesRestoreTheirCallerAndDisposeIsIdempotent()
    {
        var original = CultureInfo.CurrentUICulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            using (var outer = new ImportUiCultureScope())
            {
                using (new ImportUiCultureScope()) Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
                Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
                outer.Dispose();
                Assert.Equal("", CultureInfo.CurrentUICulture.Name);
                CultureInfo.CurrentUICulture = CultureInfo.GetCultureInfo("de-DE");
            }
            Assert.Equal("de-DE", CultureInfo.CurrentUICulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = original;
        }
    }

    [Theory]
    [InlineData("FullSync")]
    [InlineData("MoveSync")]
    [InlineData("CategorySync")]
    [InlineData("ProductSync")]
    [InlineData("VariantGroupSync")]
    [InlineData("VariantSync")]
    [InlineData("ProductUpdateSync")]
    [InlineData("VariantUpdateSync")]
    [InlineData("CategoryUpdateSync")]
    [InlineData("SyncProductMedia")]
    [InlineData("SyncVariantMedia")]
    public void ImportEntryPointsSetUiCultureAndRestoreItOnFailure(string entryPoint)
    {
        var originalUi = CultureInfo.CurrentUICulture;
        var originalFormatting = CultureInfo.CurrentCulture;
        try
        {
            CultureInfo.CurrentUICulture = CultureInfo.InvariantCulture;
            CultureInfo.CurrentCulture = CultureInfo.GetCultureInfo("is-IS");
            var factory = new Mock<IUmbracoContextFactory>();
            factory.Setup(x => x.EnsureUmbracoContext()).Callback(() =>
            {
                Assert.Equal("en-US", CultureInfo.CurrentUICulture.Name);
                Assert.Equal("is-IS", CultureInfo.CurrentCulture.Name);
            }).Throws(new InvalidOperationException("Stop before import mutations"));
#if NET8_0
            var service = new ImportService(factory.Object, null!, null!, null!, null!,
                NullLogger<ImportService>.Instance, null!, null!, null!);
#else
            var service = new ImportService(factory.Object, null!, null!, null!, null!,
                NullLogger<ImportService>.Instance, null!, null!, null!, null!);
#endif
            var error = Assert.Throws<InvalidOperationException>(() => Run(service, entryPoint));
            Assert.Equal("Stop before import mutations", error.Message);
            factory.Verify(x => x.EnsureUmbracoContext(), Times.Once);
            Assert.Equal("", CultureInfo.CurrentUICulture.Name);
            Assert.Equal("is-IS", CultureInfo.CurrentCulture.Name);
        }
        finally
        {
            CultureInfo.CurrentUICulture = originalUi;
            CultureInfo.CurrentCulture = originalFormatting;
        }
    }

    private static void Run(ImportService service, string entryPoint)
    {
        var data = new ImportData { MediaRootKey = Guid.Empty };
        switch (entryPoint)
        {
            case "FullSync": service.FullSync(data); break;
            case "MoveSync": service.MoveSync(data); break;
            case "CategorySync": service.CategorySync(data, Guid.Empty); break;
            case "ProductSync": service.ProductSync(new ImportProduct { Identifier = "test", NodeName = "Test", Title = [] }, null, Guid.Empty); break;
            case "VariantGroupSync": service.VariantGroupSync(new ImportVariantGroup { Identifier = "test", NodeName = "Test", Title = [] }, Guid.Empty, Guid.Empty); break;
            case "VariantSync": service.VariantSync(new ImportVariant { Identifier = "test", NodeName = "Test", Title = [] }, Guid.Empty, Guid.Empty); break;
            case "ProductUpdateSync": service.ProductUpdateSync(new ImportProduct { Identifier = "test", NodeName = "Test", Title = [] }, null, Guid.Empty); break;
            case "VariantUpdateSync": service.VariantUpdateSync(new ImportVariant { Identifier = "test", NodeName = "Test", Title = [] }, null); break;
            case "CategoryUpdateSync": service.CategoryUpdateSync(new ImportCategory { Identifier = "test", NodeName = "Test", Title = [], ParentIdentifier = "parent" }, null); break;
            case "SyncProductMedia": service.SyncProductMedia("test", [], Guid.Empty, default, default); break;
            case "SyncVariantMedia": service.SyncVariantMedia("test", [], Guid.Empty, default, default); break;
            default: throw new ArgumentOutOfRangeException(nameof(entryPoint));
        }
    }
}
