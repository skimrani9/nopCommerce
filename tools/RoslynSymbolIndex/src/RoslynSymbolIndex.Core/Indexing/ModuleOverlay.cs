namespace RoslynSymbolIndex.Core.Indexing;

public sealed class ServiceMapping
{
    public required string Name { get; set; }
    public required string ArtifactProjectName { get; set; }
}

public static class ModuleOverlay
{
    public static string ResolveProjectModule(string projectName, string? filePath, string? namespaceName)
    {
        if (!string.IsNullOrWhiteSpace(filePath))
        {
            var normalized = filePath.Replace('\\', '/');
            if (projectName.Equals("Nop.Services", StringComparison.OrdinalIgnoreCase))
            {
                var match = ExtractFolderAfter(normalized, "Nop.Services/");
                if (match is not null)
                    return match;
            }
        }

        if (!string.IsNullOrWhiteSpace(namespaceName))
        {
            var nsParts = namespaceName.Split('.');
            if (nsParts.Length >= 3 && nsParts[0] == "Nop" && nsParts[1] == "Services")
                return nsParts[2];
        }

        return projectName switch
        {
            "Nop.Web" => "Web",
            "Nop.Web.Framework" => "Framework",
            "Nop.Data" => "Data",
            "Nop.Core" => "Core",
            _ => projectName
        };
    }

    public static string ResolveBusinessModule(string? filePath, string? namespaceName, string? className)
    {
        var haystack = $"{filePath} {namespaceName} {className}".ToLowerInvariant();

        if (haystack.Contains("security") || haystack.Contains("login") || haystack.Contains("authentication"))
            return "Admin Login & Security";

        if (haystack.Contains("homecontroller") || haystack.Contains("dashboard"))
            return "Admin Dashboard";

        if (haystack.Contains("catalog") || haystack.Contains("productcontroller") || haystack.Contains("productservice"))
            return "Product Management";

        if (haystack.Contains("categorycontroller") || haystack.Contains("categoryservice"))
            return "Category Management";

        if (haystack.Contains("orderservice") || haystack.Contains("ordercontroller"))
            return "Order Management";

        if (haystack.Contains("shipment") || haystack.Contains("shipping"))
            return haystack.Contains("shipment") ? "Shipment Management" : "Shipping Configuration";

        if (haystack.Contains("customerservice") || haystack.Contains("customercontroller"))
            return "Customer Management";

        if (haystack.Contains("discount"))
            return "Discount Management";

        if (haystack.Contains("tax"))
            return "Tax Configuration";

        if (haystack.Contains("payment"))
            return "Payment Configuration";

        return "General";
    }

    public static Dictionary<string, ServiceMapping> LoadServiceMappings(string coverageServicesJsonPath)
    {
        if (!File.Exists(coverageServicesJsonPath))
            return new Dictionary<string, ServiceMapping>(StringComparer.OrdinalIgnoreCase);

        using var document = System.Text.Json.JsonDocument.Parse(File.ReadAllText(coverageServicesJsonPath));
        if (!document.RootElement.TryGetProperty("services", out var services))
            return new Dictionary<string, ServiceMapping>(StringComparer.OrdinalIgnoreCase);

        var map = new Dictionary<string, ServiceMapping>(StringComparer.OrdinalIgnoreCase);
        foreach (var service in services.EnumerateArray())
        {
            var artifact = service.GetProperty("artifactProjectName").GetString();
            var name = service.GetProperty("name").GetString();
            if (artifact is null || name is null)
                continue;

            map[artifact] = new ServiceMapping { Name = name, ArtifactProjectName = artifact };
        }

        return map;
    }

    private static string? ExtractFolderAfter(string normalizedPath, string marker)
    {
        var index = normalizedPath.IndexOf(marker, StringComparison.OrdinalIgnoreCase);
        if (index < 0)
            return null;

        var remainder = normalizedPath[(index + marker.Length)..];
        var slash = remainder.IndexOf('/');
        return slash > 0 ? remainder[..slash] : null;
    }
}
