using System.Diagnostics;
using System.Text.Json;
using CoverageSessionManager.Contracts;
using CoverageSessionManager.Core;
using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Artifacts;
using CoverageSessionManager.Infrastructure.Collect;

namespace CoverageSessionManager.Infrastructure.Sessions;

public sealed class TcWindowOrchestrator : ITcWindowClient
{
    private readonly CoverageServicesConfig _config;
    private readonly SessionStateStore _store;
    private readonly DotNetCoverageSnapshotService _snapshotService;
    private readonly string _repoRoot;

    public TcWindowOrchestrator(
        CoverageServicesConfig config,
        SessionStateStore store,
        string repoRoot)
    {
        _config = config;
        _store = store;
        _repoRoot = repoRoot;
        _snapshotService = new DotNetCoverageSnapshotService(config, repoRoot);
    }

    public Task<TcStartResult> TcStartAsync(TcStartRequest request, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(request.SessionId);

        if (metadata.Status != SessionStatus.Running)
            throw new InvalidOperationException($"Session is not running: {metadata.Status}");

        if (!string.IsNullOrWhiteSpace(metadata.ActiveTestCaseId))
            throw new InvalidOperationException($"Another test case is active: {metadata.ActiveTestCaseId}");

        var ordinal = metadata.TestCases.Count + 1;
        var (domainServices, businessModule) = DomainFilterResolver.Resolve(request.TestCaseId, _config);
        var collectSessionId = metadata.CoverageCollectSessionId ?? $"csm-{request.SessionId}";
        var resetMode = _config.Collection.ResetCountersAfterSnapshot;

        string? startSnapshotRelative = null;
        if (!resetMode)
        {
            var snapshotFile = $"{ordinal:D3}-{request.TestCaseId}-start-full.cobertura.xml";
            var snapshotPath = Path.Combine(_store.GetSessionDirectory(request.SessionId), "snapshots", snapshotFile);

            RecordSnapshotLatency(request.SessionId, request.TestCaseId, "start",
                () => _snapshotService.TakeSnapshot(collectSessionId, snapshotPath));

            startSnapshotRelative = Path.Combine("snapshots", snapshotFile);
        }

        var record = new TestCaseRecord
        {
            Id = request.TestCaseId,
            Description = request.Description,
            FeaturePath = request.FeaturePath,
            Tags = request.Tags?.ToList() ?? [],
            TcStartRegistered = true,
            StartedAtUtc = request.StartedAtUtc ?? DateTimeOffset.UtcNow,
            SnapshotOrdinal = ordinal,
            DomainFilter = domainServices.ToList(),
            BusinessModule = businessModule ?? ModuleByPrefix.Resolve(request.TestCaseId),
            StartSnapshot = resetMode ? TcCoverageAttribution.ResetWindowMarker : startSnapshotRelative!
        };

        metadata.TestCases.Add(record);
        metadata.ActiveTestCaseId = request.TestCaseId;
        metadata.Phase = SessionPhase.TcActive;
        _store.Save(metadata);

        return Task.FromResult(new TcStartResult
        {
            TestCaseId = request.TestCaseId,
            SnapshotOrdinal = ordinal,
            DomainFilter = domainServices,
            StartSnapshotPath = record.StartSnapshot!
        });
    }

    public async Task<TcEndResult> TcEndAsync(TcEndRequest request, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(request.SessionId);

        if (metadata.Status != SessionStatus.Running)
            throw new InvalidOperationException($"Session is not running: {metadata.Status}");

        if (!string.Equals(metadata.ActiveTestCaseId, request.TestCaseId, StringComparison.OrdinalIgnoreCase))
            throw new InvalidOperationException(
                $"Active test case mismatch. Expected {metadata.ActiveTestCaseId}, got {request.TestCaseId}");

        var record = metadata.TestCases.LastOrDefault(t =>
            string.Equals(t.Id, request.TestCaseId, StringComparison.OrdinalIgnoreCase));

        if (record is null || !record.TcStartRegistered)
            throw new InvalidOperationException($"No registered tc/start for {request.TestCaseId}");

        var resetMode = _config.Collection.ResetCountersAfterSnapshot;
        if (!resetMode && string.IsNullOrWhiteSpace(record.StartSnapshot))
            throw new InvalidOperationException($"No registered tc/start for {request.TestCaseId}");

        await ApplyDrainAsync(cancellationToken);

        var collectSessionId = metadata.CoverageCollectSessionId ?? $"csm-{request.SessionId}";
        var endSnapshotFile = $"{record.SnapshotOrdinal:D3}-{request.TestCaseId}-end-full.cobertura.xml";
        var endSnapshotPath = Path.Combine(_store.GetSessionDirectory(request.SessionId), "snapshots", endSnapshotFile);

        RecordSnapshotLatency(request.SessionId, request.TestCaseId, "end",
            () => _snapshotService.TakeSnapshot(collectSessionId, endSnapshotPath, resetCountersAfterSnapshot: resetMode));

        string? startPath = null;
        if (!resetMode)
            startPath = Path.Combine(_store.GetSessionDirectory(request.SessionId), record.StartSnapshot!);

        var delta = TcCoverageAttribution.ResolveTestCaseDelta(resetMode, startPath, endSnapshotPath);
        var (linesCovered, _, lineRate) = CoberturaHitDiff.Summarize(delta);

        var testcaseServicesDir = Path.Combine(_store.GetSessionDirectory(request.SessionId), "testcases", request.TestCaseId, "services");
        var artifacts = CoberturaPackageSplitter.SplitAndWrite(
            delta,
            testcaseServicesDir,
            _config.Services,
            record.DomainFilter);

        record.Status = request.Status;
        record.TcEndReceived = true;
        record.FinishedAtUtc = request.FinishedAtUtc ?? DateTimeOffset.UtcNow;
        record.EndSnapshot = Path.Combine("snapshots", endSnapshotFile);
        record.DeltaLinesCovered = linesCovered;
        record.DeltaLineRate = lineRate;
        record.Artifacts = artifacts.ToDictionary(
            kvp => kvp.Key,
            kvp => Path.GetRelativePath(_store.GetSessionDirectory(request.SessionId), kvp.Value).Replace('\\', '/'));

        var testcaseMetadataPath = Path.Combine(_store.GetSessionDirectory(request.SessionId), "testcases", request.TestCaseId, "metadata.json");
        Directory.CreateDirectory(Path.GetDirectoryName(testcaseMetadataPath)!);
        await File.WriteAllTextAsync(testcaseMetadataPath, JsonSerializer.Serialize(record, new JsonSerializerOptions { WriteIndented = true }), cancellationToken);

        metadata.ActiveTestCaseId = null;
        metadata.Phase = SessionPhase.InterTcGap;
        _store.Save(metadata);

        return new TcEndResult
        {
            TestCaseId = request.TestCaseId,
            DeltaLinesCovered = linesCovered,
            DeltaLineRate = lineRate,
            Artifacts = record.Artifacts
        };
    }

    private void RecordSnapshotLatency(string sessionId, string testCaseId, string phase, Action takeSnapshot)
    {
        var sw = Stopwatch.StartNew();
        takeSnapshot();
        sw.Stop();

        var logPath = Path.Combine(_store.GetSessionDirectory(sessionId), "logs", "snapshot-latency.jsonl");
        Directory.CreateDirectory(Path.GetDirectoryName(logPath)!);
        var entry = JsonSerializer.Serialize(new
        {
            testCaseId,
            phase,
            elapsedMs = sw.ElapsedMilliseconds,
            recordedAtUtc = DateTimeOffset.UtcNow
        });
        File.AppendAllText(logPath, entry + Environment.NewLine);
    }

    private async Task ApplyDrainAsync(CancellationToken cancellationToken)
    {
        switch (_config.Drain.Mode.ToLowerInvariant())
        {
            case "none":
                return;
            case "poll":
                var deadline = DateTime.UtcNow.AddSeconds(_config.Drain.MaxWaitSeconds);
                while (DateTime.UtcNow < deadline)
                {
                    cancellationToken.ThrowIfCancellationRequested();
                    await Task.Delay(_config.Drain.PollIntervalMs, cancellationToken);
                    return;
                }
                return;
            default:
                await Task.Delay(TimeSpan.FromSeconds(_config.Drain.FixedSeconds), cancellationToken);
                return;
        }
    }
}
