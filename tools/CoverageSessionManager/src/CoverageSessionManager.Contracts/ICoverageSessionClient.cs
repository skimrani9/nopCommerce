namespace CoverageSessionManager.Contracts;

public enum SessionStatus
{
    Created,
    Building,
    Starting,
    Running,
    Stopping,
    Collecting,
    Completed,
    Failed,
    Aborted
}

public enum SessionPhase
{
    SuiteRunning,
    TcActive,
    InterTcGap,
    Stopped
}

public sealed class CoverageSessionDescriptor
{
    public required string SessionId { get; init; }
    public required string SessionDirectory { get; init; }
    public SessionStatus Status { get; init; }
}

public sealed class CoverageSessionStatus
{
    public required string SessionId { get; init; }
    public SessionStatus Status { get; init; }
    public SessionPhase Phase { get; init; }
    public string? ActiveTestCaseId { get; init; }
    public int RegisteredTestCaseCount { get; init; }
}

public sealed class TcStartRequest
{
    public required string SessionId { get; init; }
    public required string TestCaseId { get; init; }
    public required string Description { get; init; }
    public string? FeaturePath { get; init; }
    public IReadOnlyList<string>? Tags { get; init; }
    public DateTimeOffset? StartedAtUtc { get; init; }
}

public sealed class TcEndRequest
{
    public required string SessionId { get; init; }
    public required string TestCaseId { get; init; }
    public required string Status { get; init; }
    public DateTimeOffset? FinishedAtUtc { get; init; }
}

public sealed class TcStartResult
{
    public required string TestCaseId { get; init; }
    public int SnapshotOrdinal { get; init; }
    public required IReadOnlyList<string> DomainFilter { get; init; }
    public required string StartSnapshotPath { get; init; }
}

public sealed class TcEndResult
{
    public required string TestCaseId { get; init; }
    public int DeltaLinesCovered { get; init; }
    public double DeltaLineRate { get; init; }
    public required IReadOnlyDictionary<string, string> Artifacts { get; init; }
}

public sealed class CoverageSessionOptions
{
    public string? Label { get; init; }
}

public sealed class SessionValidationResult
{
    public bool IsValid { get; init; }
    public IReadOnlyList<string> MissingEnds { get; init; } = [];
    public IReadOnlyList<string> OrphanStarts { get; init; } = [];
    public IReadOnlyList<string> MissingArtifacts { get; init; } = [];
    public IReadOnlyList<string> ZeroHitServices { get; init; } = [];
    public IReadOnlyList<string> Errors { get; init; } = [];
}

public interface ICoverageSessionClient
{
    Task<CoverageSessionDescriptor> CreateAsync(CoverageSessionOptions? options = null, CancellationToken cancellationToken = default);
    Task StartAsync(string sessionId, CancellationToken cancellationToken = default);
    Task StopAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<CoverageSessionStatus> GetStatusAsync(string sessionId, CancellationToken cancellationToken = default);
    Task<SessionValidationResult> ValidateAsync(string sessionId, CancellationToken cancellationToken = default);
}

public interface ITcWindowClient
{
    Task<TcStartResult> TcStartAsync(TcStartRequest request, CancellationToken cancellationToken = default);
    Task<TcEndResult> TcEndAsync(TcEndRequest request, CancellationToken cancellationToken = default);
}
