using System.Xml.Linq;
using RoslynSymbolIndex.Core.Mapping;
using RoslynSymbolIndex.Core.Models;
using Xunit;

namespace RoslynSymbolIndex.Tests;

public class CoverageIntelligenceMapperTests
{
    [Fact]
    public void Map_ResolvesRoslynLineHitsToTestCases()
    {
        var repoRoot = CreateRepoRoot("ProductService.cs");
        var sessionDir = Path.Combine(Path.GetTempPath(), "rsi-map-" + Guid.NewGuid().ToString("N"));
        var testcaseDir = Path.Combine(sessionDir, "testcases", "TC-NC-T31001", "services");
        Directory.CreateDirectory(testcaseDir);

        var sourceFile = Path.Combine(repoRoot, "src", "Libraries", "Nop.Services", "Catalog", "ProductService.cs");
        SaveCobertura(testcaseDir, "nop-services.cobertura.xml", sourceFile, "ProductService", 10);

        var symbolIndex = new SymbolIndexDocument
        {
            SolutionFilter = "src/NopCommerce.sln",
            Symbols = [
                new SymbolEntry
                {
                    Id = "Nop.Services.Catalog.ProductService.InsertProductAsync",
                    Namespace = "Nop.Services.Catalog",
                    ClassName = "ProductService",
                    MethodName = "InsertProductAsync",
                    FullyQualifiedName = "Nop.Services.Catalog.ProductService.InsertProductAsync",
                    File = "src/Libraries/Nop.Services/Catalog/ProductService.cs",
                    StartLine = 8,
                    EndLine = 12,
                    Project = "Nop.Services",
                    ServiceKey = "nop-services",
                    ProjectModule = "Catalog",
                    BusinessModule = "Product Management"
                }
            ],
            LineMap = new Dictionary<string, string>
            {
                ["src/Libraries/Nop.Services/Catalog/ProductService.cs:10"] =
                    "Nop.Services.Catalog.ProductService.InsertProductAsync"
            },
            Projects = new Dictionary<string, ProjectIndexMetadata>
            {
                ["Nop.Services"] = new() { ServiceKey = "nop-services", AssemblyName = "Nop.Services", ProjectModule = "Catalog" }
            }
        };

        var mapper = new CoverageIntelligenceMapper();
        var map = mapper.Map(repoRoot, symbolIndex, sessionDir);

        Assert.Contains(map.Methods, m =>
            m.FullyQualifiedName.Contains("InsertProductAsync") &&
            m.TestCases.Contains("TC-NC-T31001") &&
            m.Resolution == "roslyn");

        Directory.Delete(sessionDir, true);
        Directory.Delete(repoRoot, true);
    }

    [Fact]
    public void Map_ParsesPackagesWrapper()
    {
        var repoRoot = CreateRepoRoot("CategoryService.cs");
        var sessionDir = Path.Combine(Path.GetTempPath(), "rsi-map-" + Guid.NewGuid().ToString("N"));
        var testcaseDir = Path.Combine(sessionDir, "testcases", "TC-NC-T32001", "services");
        Directory.CreateDirectory(testcaseDir);

        var sourceFile = Path.Combine(repoRoot, "src", "Libraries", "Nop.Services", "Catalog", "CategoryService.cs");
        SaveCobertura(testcaseDir, "nop-services.cobertura.xml", sourceFile, "Nop.Services.Catalog.CategoryService", 20);

        var symbolIndex = new SymbolIndexDocument
        {
            LineMap = new Dictionary<string, string>
            {
                ["src/Libraries/Nop.Services/Catalog/CategoryService.cs:20"] =
                    "Nop.Services.Catalog.CategoryService.InsertCategoryAsync"
            },
            Symbols = [
                new SymbolEntry
                {
                    Id = "Nop.Services.Catalog.CategoryService.InsertCategoryAsync",
                    Namespace = "Nop.Services.Catalog",
                    ClassName = "CategoryService",
                    MethodName = "InsertCategoryAsync",
                    FullyQualifiedName = "Nop.Services.Catalog.CategoryService.InsertCategoryAsync",
                    File = "src/Libraries/Nop.Services/Catalog/CategoryService.cs",
                    StartLine = 18,
                    EndLine = 25,
                    Project = "Nop.Services",
                    ServiceKey = "nop-services"
                }
            ]
        };

        var map = new CoverageIntelligenceMapper().Map(repoRoot, symbolIndex, sessionDir);

        Assert.NotEmpty(map.Methods);
        Assert.Contains(map.Methods, m => m.TestCases.Contains("TC-NC-T32001"));

        Directory.Delete(sessionDir, true);
        Directory.Delete(repoRoot, true);
    }

    [Fact]
    public void Map_SkipsExcludedGeneratedPaths()
    {
        var repoRoot = CreateRepoRoot("ProductService.cs");
        var sessionDir = Path.Combine(Path.GetTempPath(), "rsi-map-" + Guid.NewGuid().ToString("N"));
        var testcaseDir = Path.Combine(sessionDir, "testcases", "TC-NC-T31001", "services");
        Directory.CreateDirectory(testcaseDir);

        var generatedFile = Path.Combine(
            repoRoot,
            "src",
            "Libraries",
            "Nop.Services",
            "obj",
            "Debug",
            "net10.0",
            "Generated.g.cs");
        Directory.CreateDirectory(Path.GetDirectoryName(generatedFile)!);
        File.WriteAllText(generatedFile, "// generated");

        SaveCobertura(testcaseDir, "nop-services.cobertura.xml", generatedFile, "Generated", 1);

        var map = new CoverageIntelligenceMapper().Map(repoRoot, new SymbolIndexDocument(), sessionDir);

        Assert.Empty(map.Methods);

        Directory.Delete(sessionDir, true);
        Directory.Delete(repoRoot, true);
    }

    private static string CreateRepoRoot(string fileName)
    {
        var repoRoot = Path.Combine(Path.GetTempPath(), "rsi-repo-" + Guid.NewGuid().ToString("N"));
        var sourceFile = Path.Combine(repoRoot, "src", "Libraries", "Nop.Services", "Catalog", fileName);
        Directory.CreateDirectory(Path.GetDirectoryName(sourceFile)!);
        File.WriteAllText(sourceFile, "// test");
        return repoRoot;
    }

    private static void SaveCobertura(
        string testcaseDir,
        string outputName,
        string sourceFile,
        string className,
        int lineNumber)
    {
        var line = new XElement("line", new XAttribute("number", lineNumber), new XAttribute("hits", 2));
        var lines = new XElement("lines", line);
        var cls = new XElement("class",
            new XAttribute("name", className),
            new XAttribute("filename", sourceFile),
            lines);
        var package = new XElement("package",
            new XAttribute("name", "Nop.Services"),
            new XElement("classes", cls));
        var cobertura = new XDocument(new XElement("coverage", new XElement("packages", package)));
        cobertura.Save(Path.Combine(testcaseDir, outputName));
    }
}
