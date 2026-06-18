using RoslynSymbolIndex.Core.Indexing;
using RoslynSymbolIndex.Core.Mapping;
using RoslynSymbolIndex.Core.Models;
using System.Text.Json;

string? GetArg(string[] commandArgs, string name)
{
    for (var i = 0; i < commandArgs.Length - 1; i++)
    {
        if (string.Equals(commandArgs[i], name, StringComparison.OrdinalIgnoreCase))
            return commandArgs[i + 1];
    }

    return null;
}

void PrintUsage()
{
    Console.WriteLine("""
        Roslyn Symbol Index CLI (Phase 3)

        Commands:
          index --repo-root <path> --solution <sln-relative> --out <path>
          map --symbol-index <path> --session <session-dir> [--matrix <path>]
          spot-check --session <session-dir> [--symbol-index <path>]
          spike --repo-root <path> [--solution <sln-relative>]
        """);
}

var commandArgs = Environment.GetCommandLineArgs().Skip(1).ToArray();
if (commandArgs.Length == 0)
{
    PrintUsage();
    return 1;
}

try
{
    switch (commandArgs[0].ToLowerInvariant())
    {
        case "index":
            var repoRoot = Path.GetFullPath(GetArg(commandArgs, "--repo-root") ?? Directory.GetCurrentDirectory());
            var solution = GetArg(commandArgs, "--solution") ?? "src/NopCommerce.sln";
            var output = GetArg(commandArgs, "--out") ?? Path.Combine(repoRoot, "Data", "symbol-index", "symbol-index.json");
            var coverageConfig = GetArg(commandArgs, "--coverage-config");

            var builder = new SymbolIndexBuilder();
            var index = await builder.BuildAsync(repoRoot, solution, output, coverageConfig);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                output,
                projects = index.Stats.Projects,
                files = index.Stats.Files,
                methods = index.Stats.Methods
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;

        case "map":
            var symbolIndexPath = GetArg(commandArgs, "--symbol-index")
                ?? throw new ArgumentException("map requires --symbol-index");
            var sessionDir = GetArg(commandArgs, "--session")
                ?? throw new ArgumentException("map requires --session");
            var matrixPath = GetArg(commandArgs, "--matrix");

            if (!File.Exists(symbolIndexPath))
                throw new FileNotFoundException($"Symbol index not found: {symbolIndexPath}");

            var repoForMap = Path.GetFullPath(GetArg(commandArgs, "--repo-root") ?? FindRepoRoot(sessionDir));
            var symbolIndex = JsonSerializer.Deserialize<SymbolIndexDocument>(
                File.ReadAllText(symbolIndexPath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("Unable to parse symbol index.");

            if (matrixPath is null)
            {
                var sessionId = Path.GetFileName(sessionDir.TrimEnd(Path.DirectorySeparatorChar));
                matrixPath = Path.Combine(repoForMap, "Data", "coverage-runs", sessionId, "testcase-matrix.json");
                if (!File.Exists(matrixPath))
                    matrixPath = null;
            }

            var mapper = new CoverageIntelligenceMapper();
            var map = mapper.Map(repoForMap, symbolIndex, sessionDir, matrixPath);
            mapper.WriteOutputs(map, sessionDir, repoForMap);

            Console.WriteLine(JsonSerializer.Serialize(new
            {
                sessionId = map.SessionId,
                methods = map.Methods.Count,
                files = map.ByFile.Count,
                intelligenceMap = Path.Combine(sessionDir, "coverage_intelligence_map.json"),
                methodMatrix = Path.Combine(repoForMap, "Data", "coverage-runs", map.SessionId, "method-coverage-matrix.json")
            }, new JsonSerializerOptions { WriteIndented = true }));
            return 0;

        case "spot-check":
            var checkSession = GetArg(commandArgs, "--session")
                ?? throw new ArgumentException("spot-check requires --session");
            var checkRepo = Path.GetFullPath(GetArg(commandArgs, "--repo-root") ?? FindRepoRoot(checkSession));
            var checkIndexPath = GetArg(commandArgs, "--symbol-index")
                ?? Path.Combine(checkRepo, "Data", "symbol-index", "symbol-index.json");
            var intelligenceMapPath = Path.Combine(checkSession, "coverage_intelligence_map.json");

            if (!File.Exists(intelligenceMapPath))
            {
                if (!File.Exists(checkIndexPath))
                    throw new FileNotFoundException($"Symbol index not found: {checkIndexPath}");

                var checkIndex = JsonSerializer.Deserialize<SymbolIndexDocument>(
                    File.ReadAllText(checkIndexPath),
                    new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                    ?? throw new InvalidOperationException("Unable to parse symbol index.");

                var checkMatrix = Path.Combine(
                    checkRepo,
                    "Data",
                    "coverage-runs",
                    Path.GetFileName(checkSession.TrimEnd(Path.DirectorySeparatorChar)),
                    "testcase-matrix.json");
                var checkMap = new CoverageIntelligenceMapper().Map(
                    checkRepo,
                    checkIndex,
                    checkSession,
                    File.Exists(checkMatrix) ? checkMatrix : null);
                new CoverageIntelligenceMapper().WriteOutputs(checkMap, checkSession, checkRepo);
                intelligenceMapPath = Path.Combine(checkSession, "coverage_intelligence_map.json");
            }

            var intelligenceMap = JsonSerializer.Deserialize<CoverageIntelligenceMap>(
                File.ReadAllText(intelligenceMapPath),
                new JsonSerializerOptions { PropertyNameCaseInsensitive = true })
                ?? throw new InvalidOperationException("Unable to parse coverage intelligence map.");

            var spotResults = SpotCheckValidator.Validate(intelligenceMap);
            Console.WriteLine(JsonSerializer.Serialize(new
            {
                sessionId = intelligenceMap.SessionId,
                passed = spotResults.Count(r => r.Passed),
                total = spotResults.Count,
                results = spotResults.Select(r => new
                {
                    r.TestCaseId,
                    r.Passed,
                    matchCount = r.Matches.Count,
                    samples = r.Matches.Take(5).Select(m => m.FullyQualifiedName)
                })
            }, new JsonSerializerOptions { WriteIndented = true }));

            return spotResults.All(r => r.Passed) ? 0 : 2;

        case "spike":
            var spikeRoot = Path.GetFullPath(GetArg(commandArgs, "--repo-root") ?? Directory.GetCurrentDirectory());
            var spikeSolution = GetArg(commandArgs, "--solution") ?? "src/NopCommerce.sln";
            var spikeOut = Path.Combine(Path.GetTempPath(), $"symbol-index-spike-{Guid.NewGuid():N}.json");

            var spikeIndex = await new SymbolIndexBuilder().BuildAsync(spikeRoot, spikeSolution, spikeOut);
            var needles = new[] { "ProductService", "ProductController", "InsertProduct", "Login" };
            var hits = spikeIndex.Symbols
                .Where(s => needles.Any(n =>
                    s.ClassName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                    s.MethodName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
                    s.FullyQualifiedName.Contains(n, StringComparison.OrdinalIgnoreCase)))
                .Take(25)
                .Select(s => new { s.FullyQualifiedName, s.File, s.StartLine, s.EndLine, s.BusinessModule })
                .ToList();

            Console.WriteLine(JsonSerializer.Serialize(new
            {
                stats = spikeIndex.Stats,
                sampleMatches = hits
            }, new JsonSerializerOptions { WriteIndented = true }));

            try { File.Delete(spikeOut); } catch { /* ignore */ }
            return hits.Count > 0 ? 0 : 2;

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

static string FindRepoRoot(string sessionDir)
{
    var dir = Path.GetFullPath(sessionDir);
    for (var i = 0; i < 8; i++)
    {
        if (File.Exists(Path.Combine(dir, "src", "NopCommerce.sln")))
            return dir;
        dir = Path.GetDirectoryName(dir) ?? dir;
    }

    return Directory.GetCurrentDirectory();
}
