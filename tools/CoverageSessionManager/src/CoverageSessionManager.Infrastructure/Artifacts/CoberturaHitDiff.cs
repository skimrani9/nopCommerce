using System.Globalization;
using System.Xml.Linq;

namespace CoverageSessionManager.Infrastructure.Artifacts;

public static class CoberturaDocument
{
    public static IEnumerable<XElement> GetPackages(XElement root) =>
        root.Element("packages")?.Elements("package") ?? root.Elements("package");
}

public static class CoberturaHitDiff
{
    public static XDocument ComputeDelta(string? previousFullPath, string currentFullPath)
    {
        var current = XDocument.Load(currentFullPath);
        var previous = previousFullPath is not null && File.Exists(previousFullPath)
            ? XDocument.Load(previousFullPath)
            : null;

        var previousHits = previous is null
            ? new Dictionary<string, int>()
            : BuildHitMap(previous);

        var currentRoot = current.Root ?? throw new InvalidOperationException("Invalid Cobertura document.");
        var deltaRoot = new XElement(currentRoot.Name,
            currentRoot.Attributes().Where(a => a.Name.LocalName != "line-rate" && a.Name.LocalName != "lines-covered" && a.Name.LocalName != "lines-valid"));

        foreach (var package in CoberturaDocument.GetPackages(currentRoot))
        {
            var deltaPackage = new XElement(package.Name, package.Attributes());
            var packageHasLines = false;

            foreach (var cls in package.Elements("classes").Elements("class"))
            {
                var fileName = cls.Attribute("filename")?.Value ?? string.Empty;
                var deltaClass = new XElement(cls.Name, cls.Attributes());
                var linesElement = cls.Element("lines");
                if (linesElement is null)
                    continue;

                var deltaLines = new XElement("lines");
                foreach (var line in linesElement.Elements("line"))
                {
                    var number = line.Attribute("number")?.Value ?? "0";
                    var key = BuildKey(package.Attribute("name")?.Value, cls.Attribute("name")?.Value, fileName, number);
                    var currentHits = int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture);
                    previousHits.TryGetValue(key, out var previousHit);
                    var deltaHits = Math.Max(0, currentHits - previousHit);

                    if (deltaHits <= 0)
                        continue;

                    var deltaLine = new XElement(line.Name, line.Attributes());
                    deltaLine.SetAttributeValue("hits", deltaHits.ToString(CultureInfo.InvariantCulture));
                    deltaLines.Add(deltaLine);
                    packageHasLines = true;
                }

                if (deltaLines.HasElements)
                {
                    deltaClass.Add(deltaLines);
                    deltaPackage.Add(new XElement("classes", deltaClass));
                }
            }

            if (packageHasLines)
                deltaRoot.Add(deltaPackage);
        }

        RecalculateRates(deltaRoot);
        return new XDocument(deltaRoot);
    }

    public static (int LinesCovered, int LinesValid, double LineRate) Summarize(XDocument document)
    {
        var root = document.Root ?? throw new InvalidOperationException("Invalid Cobertura document.");
        var covered = 0;
        var valid = 0;

        foreach (var line in root.Descendants("line"))
        {
            valid++;
            if (int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture) > 0)
                covered++;
        }

        var rate = valid == 0 ? 0 : (double)covered / valid;
        return (covered, valid, rate);
    }

    private static Dictionary<string, int> BuildHitMap(XDocument document)
    {
        var map = new Dictionary<string, int>();
        var root = document.Root!;
        foreach (var package in CoberturaDocument.GetPackages(root))
        {
            foreach (var cls in package.Elements("classes").Elements("class"))
            {
                var fileName = cls.Attribute("filename")?.Value ?? string.Empty;
                var linesElement = cls.Element("lines");
                if (linesElement is null)
                    continue;

                foreach (var line in linesElement.Elements("line"))
                {
                    var number = line.Attribute("number")?.Value ?? "0";
                    var key = BuildKey(package.Attribute("name")?.Value, cls.Attribute("name")?.Value, fileName, number);
                    map[key] = int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture);
                }
            }
        }

        return map;
    }

    private static string BuildKey(string? package, string? className, string fileName, string lineNumber) =>
        $"{package}|{className}|{fileName}|{lineNumber}";

    private static void RecalculateRates(XElement root)
    {
        var (covered, valid, rate) = Summarize(new XDocument(root));
        root.SetAttributeValue("line-rate", rate.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeValue("lines-covered", covered.ToString(CultureInfo.InvariantCulture));
        root.SetAttributeValue("lines-valid", valid.ToString(CultureInfo.InvariantCulture));
    }
}
