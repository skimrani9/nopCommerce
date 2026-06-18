using CoverageSessionManager.Core.Configuration;
using Xunit;

namespace CoverageSessionManager.Tests;

public class DomainFilterResolverTests
{
  private static CoverageServicesConfig CreateConfig() =>
      new()
      {
          DomainFilters = [
              new DomainFilterEntry
              {
                  TestCasePrefix = "TC-NC-T31",
                  Services = ["nop-web", "nop-services"],
                  BusinessModule = "Product Management"
              },
              new DomainFilterEntry
              {
                  TestCasePrefix = "TC-NC-T29",
                  Services = ["nop-web", "nop-services"],
                  BusinessModule = "Admin Login & Security"
              }
          ],
          DefaultDomainFilter = new DefaultDomainFilter
          {
              Services = ["nop-web", "nop-services", "nop-web-framework"],
              BusinessModule = "General"
          }
      };

    [Fact]
    public void Resolve_UsesLongestPrefixMatch()
    {
        var config = CreateConfig();
        var (services, module) = DomainFilterResolver.Resolve("TC-NC-T31001", config);

        Assert.Equal(["nop-web", "nop-services"], services);
        Assert.Equal("Product Management", module);
    }

    [Fact]
    public void Resolve_FallsBackToDefaultForUnknownPrefix()
    {
        var config = CreateConfig();
        var (services, module) = DomainFilterResolver.Resolve("TC-NC-T99999", config);

        Assert.Equal(["nop-web", "nop-services", "nop-web-framework"], services);
        Assert.Equal("General", module);
    }
}
