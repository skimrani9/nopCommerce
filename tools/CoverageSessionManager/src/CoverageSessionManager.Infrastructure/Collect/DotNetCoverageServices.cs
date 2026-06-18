using System.Diagnostics;
using System.Net.Http;
using CoverageSessionManager.Core.Configuration;

namespace CoverageSessionManager.Infrastructure.Collect;

public sealed class DotNetCoverageProcessService
{
    private readonly CoverageServicesConfig _config;
    private readonly string _repoRoot;

    public DotNetCoverageProcessService(CoverageServicesConfig config, string repoRoot)
    {
        _config = config;
        _repoRoot = repoRoot;
    }

    public void BuildSolutionForCoverage(CancellationToken cancellationToken = default)
    {
        var webProjectPath = Path.Combine(_repoRoot, _config.WebProject.Replace('/', Path.DirectorySeparatorChar));
        if (!File.Exists(webProjectPath))
            throw new FileNotFoundException($"Web project not found: {webProjectPath}");

        // Build Nop.Web (and project references) instead of the full solution to avoid flaky plugin deploy paths.
        var arguments =
            $"build \"{webProjectPath}\" -c {_config.BuildConfiguration} -p:CollectCoverage=true";

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = ResolveDotnetPath(),
            Arguments = arguments,
            WorkingDirectory = _repoRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Failed to start dotnet build.");

        var buildOutput = process.StandardOutput.ReadToEnd();
        var buildError = process.StandardError.ReadToEnd();
        process.WaitForExit();
        if (process.ExitCode != 0)
        {
            throw new InvalidOperationException(
                $"dotnet build failed ({process.ExitCode}): {buildError}\n{buildOutput}");
        }

        cancellationToken.ThrowIfCancellationRequested();
    }

    public Process StartCollect(string collectSessionId, string outputPath)
    {
        var webProject = Path.Combine(_repoRoot, _config.WebProject.Replace('/', Path.DirectorySeparatorChar));
        // Nop.Web resolves App_Data/appsettings.json from the content root (cwd). Must be the web project folder.
        var webProjectDir = Path.GetDirectoryName(webProject)!;
        var outputDir = Path.GetDirectoryName(outputPath)!;
        Directory.CreateDirectory(outputDir);

        var readinessUri = new Uri(_config.ReadinessUrl);
        var listenUrl = readinessUri.GetLeftPart(UriPartial.Authority);

        var arguments =
            $"collect -id \"{collectSessionId}\" -o \"{outputPath}\" -f {_config.Collection.OutputFormat} -- " +
            $"dotnet run --project \"{webProject}\" -c {_config.BuildConfiguration} --no-launch-profile --no-build --urls \"{listenUrl}\"";

        var startInfo = new ProcessStartInfo
        {
            FileName = _config.DotnetCoveragePath,
            Arguments = arguments,
            WorkingDirectory = webProjectDir,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        };
        startInfo.Environment["ASPNETCORE_URLS"] = listenUrl;

        var process = Process.Start(startInfo)
                      ?? throw new InvalidOperationException("Failed to start dotnet-coverage collect.");

        return process;
    }

    public async Task WaitForReadinessAsync(CancellationToken cancellationToken)
    {
        using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(5) };
        var deadline = DateTime.UtcNow.AddSeconds(_config.ReadinessTimeoutSeconds);

        while (DateTime.UtcNow < deadline)
        {
            cancellationToken.ThrowIfCancellationRequested();
            try
            {
                using var response = await client.GetAsync(_config.ReadinessUrl, cancellationToken);
                if (response.IsSuccessStatusCode)
                    return;
            }
            catch
            {
                // retry until timeout
            }

            await Task.Delay(1000, cancellationToken);
        }

        throw new TimeoutException($"Readiness URL did not respond: {_config.ReadinessUrl}");
    }

    public static async Task StopProcessGracefullyAsync(Process? process, int timeoutSeconds = 120)
    {
        if (process is null || process.HasExited)
            return;

        try
        {
            if (process.MainWindowHandle != IntPtr.Zero)
                process.CloseMainWindow();
        }
        catch
        {
            // ignored
        }

        using var cts = new CancellationTokenSource(TimeSpan.FromSeconds(timeoutSeconds));
        try
        {
            await process.WaitForExitAsync(cts.Token);
        }
        catch (OperationCanceledException)
        {
            process.Kill(entireProcessTree: true);
            await process.WaitForExitAsync();
        }
    }

    public void ShutdownCollectSession(string collectSessionId)
    {
        RunCoverageCommand($"shutdown \"{collectSessionId}\"");
    }

    private void RunCoverageCommand(string arguments)
    {
        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = _config.DotnetCoveragePath,
            Arguments = arguments,
            WorkingDirectory = _repoRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        });

        if (process is not null)
        {
            process.StandardOutput.ReadToEnd();
            process.StandardError.ReadToEnd();
            process.WaitForExit(30_000);
        }
    }

    private static string ResolveDotnetPath()
    {
        var userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
        var userDotnet = Path.Combine(userProfile, ".dotnet", "dotnet.exe");
        return File.Exists(userDotnet) ? userDotnet : "dotnet";
    }

}

public sealed class DotNetCoverageSnapshotService
{
    private readonly CoverageServicesConfig _config;
    private readonly string _repoRoot;

    public DotNetCoverageSnapshotService(CoverageServicesConfig config, string repoRoot)
    {
        _config = config;
        _repoRoot = repoRoot;
    }

    public void TakeSnapshot(string collectSessionId, string outputPath, bool resetCountersAfterSnapshot = false)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);

        // Tags are optional; dotnet-coverage 18.x IPC rejects many tag strings. Output files identify snapshots.
        var arguments = BuildSnapshotArguments(collectSessionId, outputPath, resetCountersAfterSnapshot);

        using var process = Process.Start(new ProcessStartInfo
        {
            FileName = _config.DotnetCoveragePath,
            Arguments = arguments,
            WorkingDirectory = _repoRoot,
            UseShellExecute = false,
            RedirectStandardOutput = true,
            RedirectStandardError = true,
            CreateNoWindow = true
        }) ?? throw new InvalidOperationException("Failed to start dotnet-coverage snapshot.");

        process.WaitForExit(60_000);

        if (process.ExitCode != 0)
        {
            var error = process.StandardError.ReadToEnd();
            throw new InvalidOperationException($"dotnet-coverage snapshot failed ({process.ExitCode}): {error}");
        }

        if (!File.Exists(outputPath))
            throw new FileNotFoundException($"Snapshot output not found: {outputPath}");
    }

    public static string BuildSnapshotArguments(string collectSessionId, string outputPath, bool resetCountersAfterSnapshot)
    {
        var arguments = $"snapshot \"{collectSessionId}\" -o \"{outputPath}\"";
        if (resetCountersAfterSnapshot)
            arguments += " -r";
        return arguments;
    }

}
