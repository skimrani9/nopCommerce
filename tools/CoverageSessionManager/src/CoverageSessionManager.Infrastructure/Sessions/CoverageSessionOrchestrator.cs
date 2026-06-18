using System.Diagnostics;
using System.Xml.Linq;
using CoverageSessionManager.Core;
using CoverageSessionManager.Contracts;
using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Artifacts;
using CoverageSessionManager.Infrastructure.Collect;
using CoverageSessionManager.Infrastructure.Configuration;
using CoverageSessionManager.Infrastructure.Validation;

namespace CoverageSessionManager.Infrastructure.Sessions;

public sealed class CoverageSessionOrchestrator : ICoverageSessionClient
{
    private readonly CoverageServicesConfig _config;
    private readonly SessionStateStore _store;
    private readonly ProcessManager _processManager;
    private readonly CoverageArtifactValidator _artifactValidator;
    private readonly string _repoRoot;
    private Process? _collectProcess;

    public CoverageSessionOrchestrator(CoverageServicesConfig config, string toolsDirectory)
    {
        _config = config;
        _repoRoot = CoverageConfigLoader.ResolveRepoRoot(config, toolsDirectory);
        _store = new SessionStateStore(config, _repoRoot);
        _processManager = new ProcessManager(config, _repoRoot);
        _artifactValidator = new CoverageArtifactValidator();
    }

    public SessionStateStore StateStore => _store;

    public Task<CoverageSessionDescriptor> CreateAsync(CoverageSessionOptions? options = null, CancellationToken cancellationToken = default)
    {
        cancellationToken.ThrowIfCancellationRequested();
        var sessionId = SessionIdFactory.Create();
        _store.EnsureSessionSkeleton(sessionId);
        _store.AcquireLock(sessionId);

        var metadata = new SessionMetadataDocument
        {
            SessionId = sessionId,
            Label = options?.Label,
            Status = SessionStatus.Created,
            Phase = SessionPhase.Stopped,
            CreatedAtUtc = DateTimeOffset.UtcNow,
            CoverageCollectSessionId = $"csm-{sessionId}"
        };

        _store.Save(metadata);

        return Task.FromResult(new CoverageSessionDescriptor
        {
            SessionId = sessionId,
            SessionDirectory = _store.GetSessionDirectory(sessionId),
            Status = SessionStatus.Created
        });
    }

    public async Task StartAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(sessionId);
        if (metadata.Status is SessionStatus.Running)
            return;

        metadata.Status = SessionStatus.Building;
        _store.Save(metadata);

        _processManager.CoverageService.BuildSolutionForCoverage(cancellationToken);

        metadata = _store.Load(sessionId);
        metadata.Status = SessionStatus.Starting;
        _store.Save(metadata);

        var sessionDirectory = _store.GetSessionDirectory(sessionId);
        var outputPath = Path.Combine(sessionDirectory, _config.Collection.FullStackOutputFile);
        var collectSessionId = metadata.CoverageCollectSessionId ?? $"csm-{sessionId}";

        var handle = _processManager.StartCollect(sessionId, sessionDirectory, collectSessionId, outputPath);
        _collectProcess = handle.Process;
        metadata.CollectProcessId = _collectProcess.Id;
        metadata.Status = SessionStatus.Starting;
        _store.Save(metadata);

        await _processManager.CoverageService.WaitForReadinessAsync(cancellationToken);

        metadata = _store.Load(sessionId);
        metadata.Status = SessionStatus.Running;
        metadata.Phase = SessionPhase.SuiteRunning;
        metadata.StartedAtUtc = DateTimeOffset.UtcNow;
        _store.Save(metadata);

        if (_config.Collection.ResetCountersAfterSnapshot)
        {
            var snapshotsDir = Path.Combine(sessionDirectory, "snapshots");
            Directory.CreateDirectory(snapshotsDir);
            var baselinePath = Path.Combine(snapshotsDir, "000-session-ready-baseline.cobertura.xml");
            new DotNetCoverageSnapshotService(_config, _repoRoot)
                .TakeSnapshot(collectSessionId, baselinePath, resetCountersAfterSnapshot: true);
        }
    }

    public async Task StopAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(sessionId);

        if (metadata.ActiveTestCaseId is not null)
            throw new InvalidOperationException($"Cannot stop session while TC is active: {metadata.ActiveTestCaseId}");

        metadata.Status = SessionStatus.Stopping;
        _store.Save(metadata);

        var collectSessionId = metadata.CoverageCollectSessionId ?? $"csm-{sessionId}";
        _processManager.CoverageService.ShutdownCollectSession(collectSessionId);
        await DotNetCoverageProcessService.StopProcessGracefullyAsync(_collectProcess);

        metadata = _store.Load(sessionId);
        metadata.Status = SessionStatus.Collecting;
        metadata.StoppedAtUtc = DateTimeOffset.UtcNow;
        _store.Save(metadata);

        ExportSuiteLevelServices(sessionId);
        metadata = _store.Load(sessionId);
        metadata.Validation = BuildValidationMetadata(metadata);
        metadata.Status = metadata.Validation.IsValid ? SessionStatus.Completed : SessionStatus.Failed;
        metadata.Phase = SessionPhase.Stopped;
        _store.Save(metadata);

        TestCaseMatrixExporter.Export(_config, _repoRoot, metadata);

        if (_config.Phase2.FailOnMissingTcEnd &&
            (metadata.Validation.MissingEnds.Count > 0 || metadata.Validation.OrphanStarts.Count > 0))
        {
            var details = string.Join(", ", metadata.Validation.MissingEnds.Concat(metadata.Validation.OrphanStarts));
            throw new InvalidOperationException($"Session TC validation failed: {details}");
        }

        _store.ReleaseLock(sessionId);
    }

    private SessionValidationMetadata BuildValidationMetadata(SessionMetadataDocument metadata)
    {
        var sessionDirectory = _store.GetSessionDirectory(metadata.SessionId);
        var artifactResult = _artifactValidator.Validate(sessionDirectory, _config);
        var tcResult = new TcRegistrationValidator(_config).Validate(metadata);

        var errors = new List<string>();
        errors.AddRange(artifactResult.Errors);
        if (tcResult.MissingEnds.Count > 0)
            errors.Add($"Missing tc/end for: {string.Join(", ", tcResult.MissingEnds)}");
        if (tcResult.OrphanStarts.Count > 0)
            errors.Add($"Orphan tc/start: {string.Join(", ", tcResult.OrphanStarts)}");

        return new SessionValidationMetadata
        {
            MissingEnds = tcResult.MissingEnds,
            OrphanStarts = tcResult.OrphanStarts,
            SilentTcs = tcResult.SilentTcs,
            MissingArtifacts = artifactResult.MissingArtifacts,
            ZeroHitServices = artifactResult.ZeroHitServices,
            Errors = errors,
            IsValid = artifactResult.IsValid && tcResult.IsValid
        };
    }

    private void ExportSuiteLevelServices(string sessionId)
    {
        var fullStackPath = Path.Combine(
            _store.GetSessionDirectory(sessionId),
            _config.Collection.FullStackOutputFile.Replace('/', Path.DirectorySeparatorChar));

        if (!File.Exists(fullStackPath))
            return;

        var servicesDir = Path.Combine(_store.GetSessionDirectory(sessionId), "services");
        var document = XDocument.Load(fullStackPath);
        CoberturaPackageSplitter.SplitAndWrite(document, servicesDir, _config.Services);
    }

    public Task<CoverageSessionStatus> GetStatusAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(sessionId);
        return Task.FromResult(new CoverageSessionStatus
        {
            SessionId = sessionId,
            Status = metadata.Status,
            Phase = metadata.Phase,
            ActiveTestCaseId = metadata.ActiveTestCaseId,
            RegisteredTestCaseCount = metadata.TestCases.Count
        });
    }

    public Task<SessionValidationResult> ValidateAsync(string sessionId, CancellationToken cancellationToken = default)
    {
        var metadata = _store.Load(sessionId);
        var validation = BuildValidationMetadata(metadata);

        return Task.FromResult(new SessionValidationResult
        {
            IsValid = validation.IsValid,
            MissingEnds = validation.MissingEnds,
            OrphanStarts = validation.OrphanStarts,
            MissingArtifacts = validation.MissingArtifacts,
            ZeroHitServices = validation.ZeroHitServices,
            Errors = validation.Errors
        });
    }
}
