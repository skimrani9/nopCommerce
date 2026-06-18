using CoverageSessionManager.Contracts;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Core.Configuration;

public static class DomainFilterResolver
{
    public static (IReadOnlyList<string> Services, string? BusinessModule) Resolve(
        string testCaseId,
        CoverageServicesConfig config)
    {
        var match = config.DomainFilters
            .Where(f => testCaseId.StartsWith(f.TestCasePrefix, StringComparison.OrdinalIgnoreCase))
            .OrderByDescending(f => f.TestCasePrefix.Length)
            .FirstOrDefault();

        if (match is not null)
            return (match.Services, match.BusinessModule);

        return (config.DefaultDomainFilter.Services, config.DefaultDomainFilter.BusinessModule);
    }
}

public static class SessionIdFactory
{
    public static string Create() =>
        $"{DateTime.UtcNow:yyyyMMdd-HHmmss}-{Guid.NewGuid().ToString("N")[..8]}";
}

public static class ModuleByPrefix
{
    private static readonly Dictionary<string, string> Map = new(StringComparer.OrdinalIgnoreCase)
    {
        ["TC-NC-T29"] = "Admin Login & Security",
        ["TC-NC-T30"] = "Admin Dashboard",
        ["TC-NC-T31"] = "Product Management",
        ["TC-NC-T32"] = "Category Management",
        ["TC-NC-T34"] = "Order Management",
        ["TC-NC-T35"] = "Shipment Management",
        ["TC-NC-T36"] = "Customer Management",
        ["TC-NC-T37"] = "Discount Management",
        ["TC-NC-T38"] = "Tax Configuration",
        ["TC-NC-T39"] = "Shipping Configuration",
        ["TC-NC-T40"] = "Payment Configuration"
    };

    public static string Resolve(string testCaseId)
    {
        foreach (var (prefix, module) in Map.OrderByDescending(x => x.Key.Length))
        {
            if (testCaseId.StartsWith(prefix, StringComparison.OrdinalIgnoreCase))
                return module;
        }

        return "General";
    }
}
