using System.Xml.Linq;
using CoverageSessionManager.Infrastructure.Artifacts;
using Xunit;

namespace CoverageSessionManager.Tests;

public class CoberturaHitDiffTests
{
    [Fact]
    public void ComputeDelta_SubtractsPreviousHits()
    {
        var previous = CreateDocument(("MyClass", 1, 5), ("MyClass", 2, 2));
        var current = CreateDocument(("MyClass", 1, 8), ("MyClass", 2, 2), ("MyClass", 3, 1));

        var previousPath = WriteTemp(previous);
        var currentPath = WriteTemp(current);

        var delta = CoberturaHitDiff.ComputeDelta(previousPath, currentPath);
        var hits = delta.Descendants("line").Select(l => int.Parse(l.Attribute("hits")!.Value)).OrderBy(x => x).ToList();

        Assert.Equal(new[] { 1, 3 }, hits);
    }

    [Fact]
    public void ComputeDelta_WorksWithPackagesWrapper()
    {
        var previous = CreateWrappedDocument(("MyClass", 1, 2));
        var current = CreateWrappedDocument(("MyClass", 1, 5));

        var previousPath = WriteTemp(previous);
        var currentPath = WriteTemp(current);

        var delta = CoberturaHitDiff.ComputeDelta(previousPath, currentPath);
        var hits = delta.Descendants("line").Select(l => int.Parse(l.Attribute("hits")!.Value)).ToList();

        Assert.Equal(new[] { 3 }, hits);
    }

    [Fact]
    public void ComputeDelta_InterTcGapHitsExcludedFromNextTcWindow()
    {
        // TC1 window: 5 -> 10 (delta 5)
        var tc1Start = CreateDocument(("MyClass", 1, 5));
        var tc1End = CreateDocument(("MyClass", 1, 10));

        // Inter-TC gap accumulates on same line: 10 -> 15 (not attributed to TC2)
        var tc2Start = CreateDocument(("MyClass", 1, 15));
        var tc2End = CreateDocument(("MyClass", 1, 18));

        var tc1StartPath = WriteTemp(tc1Start);
        var tc1EndPath = WriteTemp(tc1End);
        var tc2StartPath = WriteTemp(tc2Start);
        var tc2EndPath = WriteTemp(tc2End);

        var tc1Delta = CoberturaHitDiff.ComputeDelta(tc1StartPath, tc1EndPath);
        var tc2Delta = CoberturaHitDiff.ComputeDelta(tc2StartPath, tc2EndPath);

        var tc1Hits = tc1Delta.Descendants("line").Sum(l => int.Parse(l.Attribute("hits")!.Value));
        var tc2Hits = tc2Delta.Descendants("line").Sum(l => int.Parse(l.Attribute("hits")!.Value));

        Assert.Equal(5, tc1Hits);
        Assert.Equal(3, tc2Hits);
    }

    [Fact]
    public void ComputeDelta_WithNullPrevious_TreatsAllPositiveHitsAsDelta()
    {
        var current = CreateDocument(("MyClass", 1, 4), ("MyClass", 2, 0), ("MyClass", 3, 2));
        var currentPath = WriteTemp(current);

        var delta = CoberturaHitDiff.ComputeDelta(previousFullPath: null, currentPath);
        var hits = delta.Descendants("line")
            .Select(l => (Line: int.Parse(l.Attribute("number")!.Value), Hits: int.Parse(l.Attribute("hits")!.Value)))
            .OrderBy(x => x.Line)
            .ToList();

        Assert.Equal(new[] { (1, 4), (3, 2) }, hits);
    }

    private static XDocument CreateDocument(params (string ClassName, int Line, int Hits)[] lines) =>
        BuildDocument(lines, wrapPackages: false);

    private static XDocument CreateWrappedDocument(params (string ClassName, int Line, int Hits)[] lines) =>
        BuildDocument(lines, wrapPackages: true);

    private static XDocument BuildDocument((string ClassName, int Line, int Hits)[] lines, bool wrapPackages)
    {
        var lineElements = lines.Select(l => new XElement("line",
            new XAttribute("number", l.Line),
            new XAttribute("hits", l.Hits)));

        var package = new XElement("package",
            new XAttribute("name", "Nop.Services"),
            new XElement("classes",
                new XElement("class",
                    new XAttribute("name", "MyClass"),
                    new XAttribute("filename", "ProductService.cs"),
                    new XElement("lines", lineElements))));

        var coverageChildren = wrapPackages
            ? new object[] { new XElement("packages", package) }
            : new object[] { package };

        return new XDocument(new XElement("coverage",
            new XAttribute("version", "1"),
            coverageChildren));
    }

    private static string WriteTemp(XDocument document)
    {
        var path = Path.Combine(Path.GetTempPath(), $"cobertura-{Guid.NewGuid():N}.xml");
        document.Save(path);
        return path;
    }
}
