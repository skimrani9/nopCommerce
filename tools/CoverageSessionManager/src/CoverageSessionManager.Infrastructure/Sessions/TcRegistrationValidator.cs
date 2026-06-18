using CoverageSessionManager.Core;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Sessions;

public sealed class TcRegistrationValidator
{
    private readonly CoverageServicesConfig _config;

    public TcRegistrationValidator(CoverageServicesConfig config)
    {
        _config = config;
    }

    public SessionValidationMetadata Validate(SessionMetadataDocument metadata)
    {
        var missingEnds = metadata.TestCases
            .Where(t => t.TcStartRegistered && !t.TcEndReceived)
            .Select(t => t.Id)
            .ToList();

        var orphanStarts = new List<string>();
        if (!string.IsNullOrWhiteSpace(metadata.ActiveTestCaseId))
            orphanStarts.Add(metadata.ActiveTestCaseId);

        return new SessionValidationMetadata
        {
            MissingEnds = missingEnds,
            OrphanStarts = orphanStarts,
            SilentTcs = missingEnds,
            IsValid = missingEnds.Count == 0 && orphanStarts.Count == 0
        };
    }
}

public static class TestCaseMatrixExporter
{
    public static void Export(CoverageServicesConfig config, string repoRoot, SessionMetadataDocument metadata)
    {
        var exportDir = Path.Combine(repoRoot, "Data", "coverage-runs", metadata.SessionId);
        Directory.CreateDirectory(exportDir);

        var rows = metadata.TestCases.Select(t => new
        {
            testCaseId = t.Id,
            module = t.BusinessModule ?? ModuleByPrefix.Resolve(t.Id),
            scenarioName = t.Description,
            featurePath = t.FeaturePath,
            status = t.Status,
            deltaLinesCovered = t.DeltaLinesCovered,
            deltaLineRate = t.DeltaLineRate,
            domainFilter = t.DomainFilter,
            artifacts = t.Artifacts
        });

        var json = System.Text.Json.JsonSerializer.Serialize(rows, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(Path.Combine(exportDir, "testcase-matrix.json"), json);
        ExportSuiteSummary(config, repoRoot, metadata);
    }

    public static void ExportSuiteSummary(CoverageServicesConfig config, string repoRoot, SessionMetadataDocument metadata)
    {
        var sessionDir = Path.Combine(repoRoot, config.CoverageRoot, metadata.SessionId);
        Directory.CreateDirectory(sessionDir);

        var summary = new
        {
            sessionId = metadata.SessionId,
            status = metadata.Status.ToString(),
            phase = metadata.Phase.ToString(),
            startedAtUtc = metadata.StartedAtUtc,
            stoppedAtUtc = metadata.StoppedAtUtc,
            registeredTestCaseCount = metadata.TestCases.Count,
            validation = metadata.Validation,
            testCases = metadata.TestCases.Select(t => new
            {
                testCaseId = t.Id,
                status = t.Status,
                tcStartRegistered = t.TcStartRegistered,
                tcEndReceived = t.TcEndReceived,
                deltaLinesCovered = t.DeltaLinesCovered,
                deltaLineRate = t.DeltaLineRate
            })
        };

        var json = System.Text.Json.JsonSerializer.Serialize(summary, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });

        File.WriteAllText(Path.Combine(sessionDir, "suite-summary.json"), json);
    }
}
