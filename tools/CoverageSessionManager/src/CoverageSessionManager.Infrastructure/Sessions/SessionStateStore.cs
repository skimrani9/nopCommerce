using System.Text.Json;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Sessions;

public sealed class SessionStateStore
{
    private static readonly JsonSerializerOptions JsonOptions = new()
    {
        WriteIndented = true,
        PropertyNamingPolicy = JsonNamingPolicy.CamelCase
    };

    private readonly CoverageServicesConfig _config;
    private readonly string _repoRoot;

    public SessionStateStore(CoverageServicesConfig config, string repoRoot)
    {
        _config = config;
        _repoRoot = repoRoot;
    }

    public string CoverageRootAbsolute =>
        Path.GetFullPath(Path.Combine(_repoRoot, _config.CoverageRoot));

    public string GetSessionDirectory(string sessionId) =>
        Path.Combine(CoverageRootAbsolute, sessionId);

    public string GetMetadataPath(string sessionId) =>
        Path.Combine(GetSessionDirectory(sessionId), "metadata.json");

    public void EnsureSessionSkeleton(string sessionId)
    {
        var sessionDir = GetSessionDirectory(sessionId);
        Directory.CreateDirectory(sessionDir);
        Directory.CreateDirectory(Path.Combine(sessionDir, "snapshots"));
        Directory.CreateDirectory(Path.Combine(sessionDir, "testcases"));
        Directory.CreateDirectory(Path.Combine(sessionDir, "services"));
        Directory.CreateDirectory(Path.Combine(sessionDir, "runtime"));
        Directory.CreateDirectory(Path.Combine(sessionDir, "logs"));
    }

    public SessionMetadataDocument Load(string sessionId)
    {
        var path = GetMetadataPath(sessionId);
        if (!File.Exists(path))
            throw new FileNotFoundException($"Session metadata not found: {sessionId}");

        var json = File.ReadAllText(path);
        return JsonSerializer.Deserialize<SessionMetadataDocument>(json, JsonOptions)
               ?? throw new InvalidOperationException($"Unable to deserialize session metadata: {sessionId}");
    }

    public void Save(SessionMetadataDocument metadata)
    {
        var path = GetMetadataPath(metadata.SessionId);
        var json = JsonSerializer.Serialize(metadata, JsonOptions);
        File.WriteAllText(path, json);
    }

    public string AcquireLock(string sessionId)
    {
        var lockPath = Path.Combine(CoverageRootAbsolute, ".active-session.lock");
        Directory.CreateDirectory(CoverageRootAbsolute);

        if (File.Exists(lockPath))
        {
            var existing = File.ReadAllText(lockPath).Trim();
            if (!string.Equals(existing, sessionId, StringComparison.OrdinalIgnoreCase))
                throw new InvalidOperationException($"Another coverage session is active: {existing}");
        }

        File.WriteAllText(lockPath, sessionId);
        return lockPath;
    }

    public void ReleaseLock(string sessionId)
    {
        var lockPath = Path.Combine(CoverageRootAbsolute, ".active-session.lock");
        if (File.Exists(lockPath) && File.ReadAllText(lockPath).Trim() == sessionId)
            File.Delete(lockPath);
    }
}
