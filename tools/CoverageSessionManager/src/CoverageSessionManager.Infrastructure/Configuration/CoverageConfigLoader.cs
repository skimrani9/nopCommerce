using System.Text.Json;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Configuration;

public static class CoverageConfigLoader
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        PropertyNameCaseInsensitive = true,
        ReadCommentHandling = JsonCommentHandling.Skip,
        AllowTrailingCommas = true
    };

    public static CoverageServicesConfig Load(string? configPath = null)
    {
        var path = configPath ?? ResolveDefaultConfigPath();
        var json = File.ReadAllText(path);
        var config = JsonSerializer.Deserialize<CoverageServicesConfig>(json, JsonOptions)
                     ?? throw new InvalidOperationException($"Unable to parse config: {path}");

        if (string.IsNullOrWhiteSpace(config.DotnetCoveragePath))
            config.DotnetCoveragePath = ResolveDotnetCoveragePath();

        return config;
    }

    public static string ResolveRepoRoot(CoverageServicesConfig config, string toolsDirectory)
    {
        var root = Path.GetFullPath(Path.Combine(toolsDirectory, config.RepoRoot));
        if (!Directory.Exists(root))
            throw new DirectoryNotFoundException($"Repo root not found: {root}");
        return root;
    }

    private static string ResolveDefaultConfigPath()
    {
        var baseDir = AppContext.BaseDirectory;
        var candidates = new[]
        {
            Path.Combine(Directory.GetCurrentDirectory(), "config", "coverage-services.json"),
            Path.Combine(Directory.GetCurrentDirectory(), "tools", "CoverageSessionManager", "config", "coverage-services.json"),
            Path.GetFullPath(Path.Combine(baseDir, "..", "..", "..", "..", "config", "coverage-services.json"))
        };

        foreach (var candidate in candidates)
        {
            if (File.Exists(candidate))
                return candidate;
        }

        throw new FileNotFoundException("coverage-services.json not found.");
    }

    private static string ResolveDotnetCoveragePath()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var defaultPath = Path.Combine(userProfile, ".dotnet", "tools", "dotnet-coverage.exe");
        if (File.Exists(defaultPath))
            return defaultPath;

        return "dotnet-coverage";
    }
}
