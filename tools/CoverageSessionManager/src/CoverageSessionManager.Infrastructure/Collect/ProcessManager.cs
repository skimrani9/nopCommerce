using System.Diagnostics;
using System.Text.Json;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Collect;

public sealed class CollectProcessHandle
{
    public required Process Process { get; init; }
    public required string SessionLogPath { get; init; }
    public required string StderrLogPath { get; init; }
}

public sealed class ProcessManager
{
    private readonly CoverageServicesConfig _config;
    private readonly string _repoRoot;
    private readonly DotNetCoverageProcessService _coverageService;

    public ProcessManager(CoverageServicesConfig config, string repoRoot)
    {
        _config = config;
        _repoRoot = repoRoot;
        _coverageService = new DotNetCoverageProcessService(config, repoRoot);
    }

    public DotNetCoverageProcessService CoverageService => _coverageService;

    public CollectProcessHandle StartCollect(
        string sessionId,
        string sessionDirectory,
        string collectSessionId,
        string outputPath)
    {
        Directory.CreateDirectory(Path.Combine(sessionDirectory, "logs"));
        Directory.CreateDirectory(Path.Combine(sessionDirectory, "runtime"));

        var sessionLogPath = Path.Combine(sessionDirectory, "logs", "session.log");
        var stderrLogPath = Path.Combine(sessionDirectory, "logs", "nop-web.stderr.log");
        File.WriteAllText(sessionLogPath, $"[{DateTimeOffset.UtcNow:O}] Starting collect session {collectSessionId}\n");
        File.WriteAllText(stderrLogPath, string.Empty);

        var process = _coverageService.StartCollect(collectSessionId, outputPath);
        AttachLogPipes(process, sessionLogPath, stderrLogPath);

        WriteProcessesManifest(sessionDirectory, sessionId, collectSessionId, process, outputPath);

        return new CollectProcessHandle
        {
            Process = process,
            SessionLogPath = sessionLogPath,
            StderrLogPath = stderrLogPath
        };
    }

    private static void AttachLogPipes(Process process, string sessionLogPath, string stderrLogPath)
    {
        process.OutputDataReceived += (_, args) =>
        {
            if (args.Data is not null)
                File.AppendAllText(sessionLogPath, args.Data + Environment.NewLine);
        };
        process.ErrorDataReceived += (_, args) =>
        {
            if (args.Data is not null)
                File.AppendAllText(stderrLogPath, args.Data + Environment.NewLine);
        };
        process.BeginOutputReadLine();
        process.BeginErrorReadLine();
    }

    private static void WriteProcessesManifest(
        string sessionDirectory,
        string sessionId,
        string collectSessionId,
        Process process,
        string outputPath)
    {
        var manifest = new
        {
            sessionId,
            collectSessionId,
            recordedAtUtc = DateTimeOffset.UtcNow,
            processes = new[]
            {
                new
                {
                    name = "dotnet-coverage-collect",
                    processId = process.Id,
                    outputPath = Path.GetRelativePath(sessionDirectory, outputPath).Replace('\\', '/')
                }
            }
        };

        var manifestPath = Path.Combine(sessionDirectory, "runtime", "processes.json");
        File.WriteAllText(manifestPath, JsonSerializer.Serialize(manifest, new JsonSerializerOptions { WriteIndented = true }));
    }
}
