using System.Globalization;
using System.Xml.Linq;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Validation;

public sealed class CoverageArtifactValidationResult
{
    public bool IsValid { get; set; }
    public List<string> MissingArtifacts { get; set; } = [];
    public List<string> ZeroHitServices { get; set; } = [];
    public List<string> Errors { get; set; } = [];
}

public sealed class CoverageArtifactValidator
{
    public CoverageArtifactValidationResult Validate(string sessionDirectory, CoverageServicesConfig config)
    {
        var result = new CoverageArtifactValidationResult();
        var servicesDir = Path.Combine(sessionDirectory, "services");
        var fullStackRelative = config.Collection.FullStackOutputFile.Replace('\\', '/');
        var fullStackPath = Path.Combine(
            sessionDirectory,
            config.Collection.FullStackOutputFile.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(fullStackPath))
            result.MissingArtifacts.Add(fullStackRelative);

        foreach (var service in config.Services.Where(s => s.Required))
        {
            var artifactRelative = $"services/{service.Name}.cobertura.xml";
            var artifactPath = Path.Combine(servicesDir, $"{service.Name}.cobertura.xml");
            if (!File.Exists(artifactPath))
            {
                result.MissingArtifacts.Add(artifactRelative);
                continue;
            }

            if (CountPositiveHits(artifactPath) == 0)
                result.ZeroHitServices.Add(service.Name);
        }

        result.IsValid = result.MissingArtifacts.Count == 0 && result.ZeroHitServices.Count == 0;
        if (!result.IsValid)
        {
            if (result.MissingArtifacts.Count > 0)
                result.Errors.Add($"Missing artifacts: {string.Join(", ", result.MissingArtifacts)}");

            if (result.ZeroHitServices.Count > 0)
                result.Errors.Add($"Zero-hit required services: {string.Join(", ", result.ZeroHitServices)}");
        }

        return result;
    }

    private static int CountPositiveHits(string artifactPath)
    {
        var document = XDocument.Load(artifactPath);
        return document.Descendants("line")
            .Count(line => int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture) > 0);
    }
}
