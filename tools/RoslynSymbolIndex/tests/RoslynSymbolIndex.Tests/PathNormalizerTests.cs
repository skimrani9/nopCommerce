using RoslynSymbolIndex.Core.Indexing;
using RoslynSymbolIndex.Core.Mapping;
using Xunit;

namespace RoslynSymbolIndex.Tests;

public class PathNormalizerTests
{
    [Fact]
    public void ToRepoRelative_StripsRepoRootAndNormalizesSeparators()
    {
        var repoRoot = @"C:\repo\nopCommerce";
        var file = @"C:\repo\nopCommerce\src\Libraries\Nop.Services\Catalog\ProductService.cs";

        Assert.Equal(
            "src/Libraries/Nop.Services/Catalog/ProductService.cs",
            PathNormalizer.ToRepoRelative(repoRoot, file));
    }

    [Fact]
    public void LineMapKeys_IncludesWithAndWithoutSrcPrefix()
    {
        var keys = PathNormalizer.LineMapKeys("src/Libraries/Nop.Services/Catalog/ProductService.cs", 42).ToList();

        Assert.Equal(2, keys.Count);
        Assert.Contains("src/Libraries/Nop.Services/Catalog/ProductService.cs:42", keys);
        Assert.Contains("Libraries/Nop.Services/Catalog/ProductService.cs:42", keys);
    }
}

public class LineMapPolicyTests
{
    [Fact]
    public void ShouldPreferCandidate_PrefersInnermostSpan()
    {
        Assert.True(LineMapPolicy.ShouldPreferCandidate(5, 20));
        Assert.False(LineMapPolicy.ShouldPreferCandidate(20, 5));
    }
}

public class CoberturaDocumentTests
{
    [Fact]
    public void GetPackages_SupportsPackagesWrapperAndLegacyRootPackages()
    {
        var wrapped = new System.Xml.Linq.XElement("coverage",
            new System.Xml.Linq.XElement("packages",
                new System.Xml.Linq.XElement("package", new System.Xml.Linq.XAttribute("name", "A"))));
        var legacy = new System.Xml.Linq.XElement("coverage",
            new System.Xml.Linq.XElement("package", new System.Xml.Linq.XAttribute("name", "B")));

        Assert.Equal("A", CoberturaDocument.GetPackages(wrapped).Single().Attribute("name")?.Value);
        Assert.Equal("B", CoberturaDocument.GetPackages(legacy).Single().Attribute("name")?.Value);
    }
}
