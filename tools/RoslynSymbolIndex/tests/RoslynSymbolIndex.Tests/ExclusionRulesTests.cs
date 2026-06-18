using RoslynSymbolIndex.Core.Indexing;
using Xunit;

namespace RoslynSymbolIndex.Tests;

public class ExclusionRulesTests
{
    [Fact]
    public void ShouldExcludeFile_SkipsMigrationsAndGenerated()
    {
        Assert.True(ExclusionRules.ShouldExcludeFile("src/Libraries/Nop.Data/Migrations/UpgradeTo470/SchemaMigration.cs"));
        Assert.True(ExclusionRules.ShouldExcludeFile("src/Presentation/Nop.Web/obj/Debug/net10.0/Nop.Web.AssemblyInfo.cs"));
        Assert.True(ExclusionRules.ShouldExcludeFile("src/Presentation/Nop.Web/Plugins/Nop.Plugin.Payments.Manual/ManualPaymentProcessor.cs"));
    }

    [Fact]
    public void ShouldExcludeFile_AllowsCoreServiceFile()
    {
        Assert.False(ExclusionRules.ShouldExcludeFile("src/Libraries/Nop.Services/Catalog/ProductService.cs"));
    }

    [Fact]
    public void ShouldIndexProject_IncludesCoreProjectsOnly()
    {
        Assert.True(ExclusionRules.ShouldIndexProject("Nop.Services"));
        Assert.False(ExclusionRules.ShouldIndexProject("Nop.Tests"));
        Assert.False(ExclusionRules.ShouldIndexProject("Nop.Plugin.Payments.Manual"));
    }
}
