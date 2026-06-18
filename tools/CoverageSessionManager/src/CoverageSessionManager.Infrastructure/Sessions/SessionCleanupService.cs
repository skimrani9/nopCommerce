using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Sessions;

public sealed class SessionCleanupService
{
    private readonly CoverageServicesConfig _config;
    private readonly string _repoRoot;

    public SessionCleanupService(CoverageServicesConfig config, string repoRoot)
    {
        _config = config;
        _repoRoot = repoRoot;
    }

    public CleanupResult Cleanup(bool force)
    {
        var coverageRoot = Path.GetFullPath(Path.Combine(_repoRoot, _config.CoverageRoot));
        var lockPath = Path.Combine(coverageRoot, ".active-session.lock");
        var result = new CleanupResult();

        if (!File.Exists(lockPath))
        {
            result.Messages.Add("No active session lock found.");
            return result;
        }

        var activeSessionId = File.ReadAllText(lockPath).Trim();
        result.ActiveSessionId = activeSessionId;

        if (!force)
        {
            result.Messages.Add($"Active session lock present for {activeSessionId}. Use --force to remove.");
            return result;
        }

        File.Delete(lockPath);
        result.LockRemoved = true;
        result.Messages.Add($"Removed active session lock for {activeSessionId}.");
        return result;
    }
}

public sealed class CleanupResult
{
    public string? ActiveSessionId { get; set; }
    public bool LockRemoved { get; set; }
    public List<string> Messages { get; set; } = [];
}
