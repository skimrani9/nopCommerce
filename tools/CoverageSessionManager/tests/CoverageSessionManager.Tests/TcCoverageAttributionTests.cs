using System.Xml.Linq;
using CoverageSessionManager.Infrastructure.Artifacts;
using Xunit;

namespace CoverageSessionManager.Tests;

public class TcCoverageAttributionTests
{
    [Fact]
    public void ResolveTestCaseDelta_ResetMode_UsesEndSnapshotAsFullWindow()
    {
        var end = CreateDocument(("MyClass", 1, 4), ("MyClass", 2, 1));
        var endPath = WriteTemp(end);

        var delta = TcCoverageAttribution.ResolveTestCaseDelta(true, startSnapshotPath: null, endPath);
        var hits = delta.Descendants("line").Select(l => int.Parse(l.Attribute("hits")!.Value)).OrderBy(x => x).ToList();

        Assert.Equal(new[] { 1, 4 }, hits);
    }

    [Fact]
    public void ResolveTestCaseDelta_ResetMode_AttributesHitsEvenWhenCodeWasWarmedEarlier()
    {
        // Cumulative diff would yield zero when start/end counters are identical.
        var warmed = CreateDocument(("MyClass", 1, 20));
        var tcEnd = CreateDocument(("MyClass", 1, 5), ("MyClass", 3, 2));

        var warmedPath = WriteTemp(warmed);
        var endPath = WriteTemp(tcEnd);

        var cumulativeDelta = CoberturaHitDiff.ComputeDelta(warmedPath, warmedPath);
        var resetDelta = TcCoverageAttribution.ResolveTestCaseDelta(true, null, endPath);

        Assert.Empty(cumulativeDelta.Descendants("line"));
        Assert.Equal(7, resetDelta.Descendants("line").Sum(l => int.Parse(l.Attribute("hits")!.Value)));
    }

    [Fact]
    public void ResolveTestCaseDelta_DeltaMode_RequiresStartSnapshot()
    {
        var end = CreateDocument(("MyClass", 1, 1));
        var endPath = WriteTemp(end);

        Assert.Throws<InvalidOperationException>(() =>
            TcCoverageAttribution.ResolveTestCaseDelta(false, startSnapshotPath: null, endPath));
    }

    [Fact]
    public void ResolveTestCaseDelta_DeltaMode_SubtractsStartFromEnd()
    {
        var start = CreateDocument(("MyClass", 1, 5));
        var end = CreateDocument(("MyClass", 1, 8));

        var startPath = WriteTemp(start);
        var endPath = WriteTemp(end);

        var delta = TcCoverageAttribution.ResolveTestCaseDelta(false, startPath, endPath);
        var hits = delta.Descendants("line").Select(l => int.Parse(l.Attribute("hits")!.Value)).ToList();

        Assert.Equal(new[] { 3 }, hits);
    }

    private static XDocument CreateDocument(params (string ClassName, int Line, int Hits)[] lines)
    {
        var lineElements = lines.Select(l => new XElement("line",
            new XAttribute("number", l.Line),
            new XAttribute("hits", l.Hits)));

        return new XDocument(new XElement("coverage",
            new XAttribute("version", "1"),
            new XElement("package",
                new XAttribute("name", "Nop.Web"),
                new XElement("classes",
                    new XElement("class",
                        new XAttribute("name", "MyClass"),
                        new XAttribute("filename", "DashboardController.cs"),
                        new XElement("lines", lineElements))))));
    }

    private static string WriteTemp(XDocument document)
    {
        var path = Path.Combine(Path.GetTempPath(), $"cobertura-{Guid.NewGuid():N}.xml");
        document.Save(path);
        return path;
    }
}
