using RoslynSymbolIndex.Core.Indexing;
using Xunit;

namespace RoslynSymbolIndex.Tests;

public class ModuleOverlayTests
{
    [Fact]
    public void ResolveBusinessModule_MapsProductAndLoginPatterns()
    {
        Assert.Equal(
            "Product Management",
            ModuleOverlay.ResolveBusinessModule(
                "src/Libraries/Nop.Services/Catalog/ProductService.cs",
                "Nop.Services.Catalog",
                "ProductService"));

        Assert.Equal(
            "Admin Login & Security",
            ModuleOverlay.ResolveBusinessModule(
                "src/Presentation/Nop.Web/Areas/Admin/Controllers/SecurityController.cs",
                "Nop.Web.Areas.Admin.Controllers",
                "SecurityController"));
    }

    [Fact]
    public void ResolveProjectModule_UsesServicesSubfolder()
    {
        Assert.Equal(
            "Catalog",
            ModuleOverlay.ResolveProjectModule(
                "Nop.Services",
                "src/Libraries/Nop.Services/Catalog/ProductService.cs",
                "Nop.Services.Catalog"));
    }
}
