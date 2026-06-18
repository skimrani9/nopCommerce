using System.Xml.Linq;
using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Validation;
using Xunit;

namespace CoverageSessionManager.Tests;

public class CoverageArtifactValidatorTests
{
    private static CoverageServicesConfig CreateConfig() =>
        new()
        {
            Collection = new CollectionConfig { FullStackOutputFile = "services/full-stack.cobertura.xml" },
            Services = [
                new ServiceConfigEntry
                {
                    Name = "nop-web",
                    ProjectPath = "src/Presentation/Nop.Web/Nop.Web.csproj",
                    ArtifactProjectName = "Nop.Web",
                    Required = true
                },
                new ServiceConfigEntry
                {
                    Name = "nop-services",
                    ProjectPath = "src/Libraries/Nop.Services/Nop.Services.csproj",
                    ArtifactProjectName = "Nop.Services",
                    Required = true
                }
            ]
        };

    [Fact]
    public void Validate_FailsWhenRequiredServiceHasZeroHits()
    {
        var sessionDir = Path.Combine(Path.GetTempPath(), "csm-validator-" + Guid.NewGuid().ToString("N"));
        var servicesDir = Path.Combine(sessionDir, "services");
        Directory.CreateDirectory(servicesDir);

        WriteServiceArtifact(servicesDir, "nop-web", hits: 3);
        WriteServiceArtifact(servicesDir, "nop-services", hits: 0);
        File.WriteAllText(Path.Combine(servicesDir, "full-stack.cobertura.xml"), "<coverage></coverage>");

        var result = new CoverageArtifactValidator().Validate(sessionDir, CreateConfig());

        Assert.False(result.IsValid);
        Assert.Contains("nop-services", result.ZeroHitServices);
    }

    [Fact]
    public void Validate_PassesWhenRequiredServicesHaveHits()
    {
        var sessionDir = Path.Combine(Path.GetTempPath(), "csm-validator-" + Guid.NewGuid().ToString("N"));
        var servicesDir = Path.Combine(sessionDir, "services");
        Directory.CreateDirectory(servicesDir);

        WriteServiceArtifact(servicesDir, "nop-web", hits: 2);
        WriteServiceArtifact(servicesDir, "nop-services", hits: 5);
        File.WriteAllText(Path.Combine(servicesDir, "full-stack.cobertura.xml"), "<coverage></coverage>");

        var result = new CoverageArtifactValidator().Validate(sessionDir, CreateConfig());

        Assert.True(result.IsValid);
        Assert.Empty(result.MissingArtifacts);
        Assert.Empty(result.ZeroHitServices);
    }

    private static void WriteServiceArtifact(string servicesDir, string serviceName, int hits)
    {
        var line = new XElement("line",
            new XAttribute("number", 1),
            new XAttribute("hits", hits));
        var lines = new XElement("lines", line);
        var cls = new XElement("class",
            new XAttribute("name", "Sample"),
            lines);
        var classes = new XElement("classes", cls);
        var package = new XElement("package",
            new XAttribute("name", serviceName),
            classes);
        var document = new XDocument(new XElement("coverage", package));

        document.Save(Path.Combine(servicesDir, $"{serviceName}.cobertura.xml"));
    }
}
