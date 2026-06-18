using System.Text.Json;
using CoverageSessionManager.Contracts;
using CoverageSessionManager.Core.Configuration;
using CoverageSessionManager.Infrastructure.Configuration;
using CoverageSessionManager.Infrastructure.Sessions;

string ResolveToolsDirectory()
{
    var candidates = new List<string> { Directory.GetCurrentDirectory(), AppContext.BaseDirectory };
    var dir = AppContext.BaseDirectory;
    for (var i = 0; i < 8; i++)
    {
        dir = Path.GetFullPath(Path.Combine(dir, ".."));
        candidates.Add(dir);
    }

    foreach (var candidate in candidates.Distinct())
    {
        if (File.Exists(Path.Combine(candidate, "config", "coverage-services.json")))
            return candidate;
    }

    throw new FileNotFoundException("Unable to locate tools/CoverageSessionManager directory.");
}

string? GetArg(string[] commandArgs, string name)
{
    for (var i = 0; i < commandArgs.Length - 1; i++)
    {
        if (string.Equals(commandArgs[i], name, StringComparison.OrdinalIgnoreCase))
            return commandArgs[i + 1];
    }

    return null;
}

bool HasFlag(string[] commandArgs, string name) =>
    commandArgs.Any(arg => string.Equals(arg, name, StringComparison.OrdinalIgnoreCase));

void PrintJson(object value) =>
    Console.WriteLine(JsonSerializer.Serialize(value, new JsonSerializerOptions { WriteIndented = true }));

void PrintUsage()
{
    Console.WriteLine("""
        Coverage Session Manager CLI (Phase 1)

        Commands:
          create [--label <text>]
          start --session-id <id>
          stop --session-id <id>
          status --session-id <id>
          validate --session-id <id>
          cleanup [--force]
          run --duration-seconds <seconds>
        """);
}

var commandArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
if (commandArgs.Length == 0)
{
    PrintUsage();
    return 1;
}

var toolsDirectory = ResolveToolsDirectory();
var config = CoverageConfigLoader.Load(Path.Combine(toolsDirectory, "config", "coverage-services.json"));
var orchestrator = new CoverageSessionOrchestrator(config, toolsDirectory);
var cleanupService = new SessionCleanupService(config, CoverageConfigLoader.ResolveRepoRoot(config, toolsDirectory));

try
{
    switch (commandArgs[0].ToLowerInvariant())
    {
        case "create":
            var label = GetArg(commandArgs, "--label");
            var descriptor = await orchestrator.CreateAsync(
                label is null ? null : new CoverageSessionOptions { Label = label });
            PrintJson(descriptor);
            return 0;

        case "start":
            var startSessionId = GetArg(commandArgs, "--session-id")
                ?? throw new ArgumentException("start requires --session-id");
            await orchestrator.StartAsync(startSessionId);
            PrintJson(new { sessionId = startSessionId, status = "Running" });
            return 0;

        case "stop":
            var stopSessionId = GetArg(commandArgs, "--session-id")
                ?? throw new ArgumentException("stop requires --session-id");
            await orchestrator.StopAsync(stopSessionId);
            var stopValidation = await orchestrator.ValidateAsync(stopSessionId);
            PrintJson(new { sessionId = stopSessionId, status = "Stopped", validation = stopValidation });
            return stopValidation.IsValid ? 0 : 2;

        case "status":
            var statusSessionId = GetArg(commandArgs, "--session-id")
                ?? throw new ArgumentException("status requires --session-id");
            var status = await orchestrator.GetStatusAsync(statusSessionId);
            PrintJson(status);
            return 0;

        case "validate":
            var validateSessionId = GetArg(commandArgs, "--session-id")
                ?? throw new ArgumentException("validate requires --session-id");
            var validation = await orchestrator.ValidateAsync(validateSessionId);
            PrintJson(validation);
            return validation.IsValid ? 0 : 2;

        case "cleanup":
            var cleanupResult = cleanupService.Cleanup(HasFlag(commandArgs, "--force"));
            PrintJson(cleanupResult);
            return cleanupResult.LockRemoved || cleanupResult.ActiveSessionId is null ? 0 : 2;

        case "run":
            var durationSeconds = int.Parse(GetArg(commandArgs, "--duration-seconds") ?? "45");
            var runDescriptor = await orchestrator.CreateAsync();
            var runSessionId = runDescriptor.SessionId;
            Console.WriteLine($"Created session {runSessionId}. Starting Nop.Web under collect...");
            await orchestrator.StartAsync(runSessionId);
            Console.WriteLine($"Session running for {durationSeconds}s — exercise http://localhost/admin if needed.");
            await Task.Delay(TimeSpan.FromSeconds(durationSeconds));
            await orchestrator.StopAsync(runSessionId);
            var runValidation = await orchestrator.ValidateAsync(runSessionId);
            PrintJson(new
            {
                sessionId = runSessionId,
                sessionDirectory = runDescriptor.SessionDirectory,
                validation = runValidation
            });
            return runValidation.IsValid ? 0 : 2;

        default:
            PrintUsage();
            return 1;
    }
}
catch (Exception exception)
{
    Console.Error.WriteLine(exception.Message);
    return 1;
}
