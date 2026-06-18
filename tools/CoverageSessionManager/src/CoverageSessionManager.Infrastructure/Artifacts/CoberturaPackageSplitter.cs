using System.Xml.Linq;
using CoverageSessionManager.Core;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Artifacts;

public static class CoberturaPackageSplitter
{
    public static IReadOnlyDictionary<string, string> SplitAndWrite(
        XDocument deltaDocument,
        string outputDirectory,
        IReadOnlyList<ServiceConfigEntry> services,
        IReadOnlyList<string>? allowedServiceNames = null)
    {
        Directory.CreateDirectory(outputDirectory);
        var artifacts = new Dictionary<string, string>();
        var allowed = allowedServiceNames?.ToHashSet(StringComparer.OrdinalIgnoreCase);

        foreach (var service in services)
        {
            if (allowed is not null && !allowed.Contains(service.Name))
                continue;

            var serviceDoc = ExtractPackage(deltaDocument, service.ArtifactProjectName);
            if (serviceDoc.Root?.Descendants("line").Any(l =>
                    int.Parse(l.Attribute("hits")?.Value ?? "0") > 0) != true)
                continue;

            var path = Path.Combine(outputDirectory, $"{service.Name}.cobertura.xml");
            serviceDoc.Save(path);
            artifacts[service.Name] = path;
        }

        return artifacts;
    }

    private static XDocument ExtractPackage(XDocument source, string assemblyName)
    {
        var root = source.Root ?? throw new InvalidOperationException("Invalid Cobertura document.");
        var matches = CoberturaDocument.GetPackages(root)
            .Where(p => string.Equals(p.Attribute("name")?.Value, assemblyName, StringComparison.OrdinalIgnoreCase)
                        || (p.Attribute("name")?.Value?.Contains(assemblyName, StringComparison.OrdinalIgnoreCase) ?? false))
            .ToList();

        var coverage = new XElement("coverage",
            new XAttribute("version", root.Attribute("version")?.Value ?? "1"),
            new XAttribute("timestamp", root.Attribute("timestamp")?.Value ?? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds().ToString()));

        var packagesElement = new XElement("packages");
        foreach (var package in matches)
            packagesElement.Add(new XElement(package));
        if (packagesElement.HasElements)
            coverage.Add(packagesElement);

        var (covered, valid, rate) = CoberturaHitDiff.Summarize(new XDocument(coverage));
        coverage.SetAttributeValue("line-rate", rate.ToString(System.Globalization.CultureInfo.InvariantCulture));
        coverage.SetAttributeValue("lines-covered", covered.ToString(System.Globalization.CultureInfo.InvariantCulture));
        coverage.SetAttributeValue("lines-valid", valid.ToString(System.Globalization.CultureInfo.InvariantCulture));
        return new XDocument(coverage);
    }
}

public static class DomainAwareAssemblyFilter
{
    public static IReadOnlyList<string> ResolveAllowedServices(string testCaseId, CoverageServicesConfig config)
    {
        var (services, _) = DomainFilterResolver.Resolve(testCaseId, config);
        return services;
    }
}
