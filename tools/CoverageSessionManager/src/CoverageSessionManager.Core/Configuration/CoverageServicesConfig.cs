using CoverageSessionManager.Contracts;

namespace CoverageSessionManager.Core.Configuration;

public sealed class CoverageServicesConfig
{
    public string CoverageRoot { get; set; } = "coverage-sessions";
    public string RepoRoot { get; set; } = "../..";
    public string SolutionFilter { get; set; } = "src/NopCommerce.sln";
    public string WebProject { get; set; } = "src/Presentation/Nop.Web/Nop.Web.csproj";
    public string ReadinessUrl { get; set; } = "http://localhost";
    public int ReadinessTimeoutSeconds { get; set; } = 300;
    public string BuildConfiguration { get; set; } = "Debug";
    public string HostUrl { get; set; } = "http://127.0.0.1:5055";
    public string DotnetCoveragePath { get; set; } = "";
    public CollectionConfig Collection { get; set; } = new();
    public DrainConfig Drain { get; set; } = new();
    public Phase2Config Phase2 { get; set; } = new();
    public List<ServiceConfigEntry> Services { get; set; } = [];
    public List<DomainFilterEntry> DomainFilters { get; set; } = [];
    public DefaultDomainFilter DefaultDomainFilter { get; set; } = new();
}

public sealed class CollectionConfig
{
    public string Provider { get; set; } = "dotnet-coverage";
    public string OutputFormat { get; set; } = "cobertura";
    public string FullStackOutputFile { get; set; } = "runtime/full-stack-live.cobertura.xml";

    /// <summary>
    /// When true, tc/end uses <c>dotnet-coverage snapshot --reset</c> so each testcase window
    /// captures only lines hit since the previous reset (not cumulative start/end diff).
    /// </summary>
    public bool ResetCountersAfterSnapshot { get; set; }
}

public sealed class DrainConfig
{
    public string Mode { get; set; } = "fixed";
    public int FixedSeconds { get; set; } = 3;
    public int MaxWaitSeconds { get; set; } = 30;
    public int PollIntervalMs { get; set; } = 250;
}

public sealed class Phase2Config
{
    public string ApiBaseUrl { get; set; } = "http://127.0.0.1:5055";
    public bool FailOnMissingTcEnd { get; set; } = true;
}

public sealed class ServiceConfigEntry
{
    public required string Name { get; set; }
    public required string ProjectPath { get; set; }
    public required string ArtifactProjectName { get; set; }
    public bool Required { get; set; }
}

public sealed class DomainFilterEntry
{
    public required string TestCasePrefix { get; set; }
    public List<string> Services { get; set; } = [];
    public string? BusinessModule { get; set; }
}

public sealed class DefaultDomainFilter
{
    public List<string> Services { get; set; } = [];
    public string BusinessModule { get; set; } = "General";
}

public sealed class TestCaseRecord
{
    public required string Id { get; set; }
    public string? Description { get; set; }
    public string? FeaturePath { get; set; }
    public List<string> Tags { get; set; } = [];
    public string? Status { get; set; }
    public bool TcStartRegistered { get; set; }
    public bool TcEndReceived { get; set; }
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? FinishedAtUtc { get; set; }
    public int SnapshotOrdinal { get; set; }
    public List<string> DomainFilter { get; set; } = [];
    public string? BusinessModule { get; set; }
    public string? StartSnapshot { get; set; }
    public string? EndSnapshot { get; set; }
    public int DeltaLinesCovered { get; set; }
    public double DeltaLineRate { get; set; }
    public Dictionary<string, string> Artifacts { get; set; } = new();
}

public sealed class SessionMetadataDocument
{
    public required string SessionId { get; set; }
    public string? Label { get; set; }
    public SessionStatus Status { get; set; }
    public SessionPhase Phase { get; set; } = SessionPhase.Stopped;
    public string? ActiveTestCaseId { get; set; }
    public string? CoverageCollectSessionId { get; set; }
    public int? CollectProcessId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? StartedAtUtc { get; set; }
    public DateTimeOffset? StoppedAtUtc { get; set; }
    public List<TestCaseRecord> TestCases { get; set; } = [];
    public SessionValidationMetadata Validation { get; set; } = new();
}

public sealed class SessionValidationMetadata
{
    public List<string> MissingEnds { get; set; } = [];
    public List<string> OrphanStarts { get; set; } = [];
    public List<string> SilentTcs { get; set; } = [];
    public List<string> MissingArtifacts { get; set; } = [];
    public List<string> ZeroHitServices { get; set; } = [];
    public List<string> Errors { get; set; } = [];
    public bool IsValid { get; set; }
}
