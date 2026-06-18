using System.Globalization;
using System.Text.Json;
using System.Xml.Linq;
using RoslynSymbolIndex.Core.Indexing;
using RoslynSymbolIndex.Core.Models;

namespace RoslynSymbolIndex.Core.Mapping;

public sealed class CoverageIntelligenceMapper
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public CoverageIntelligenceMap Map(
        string repoRoot,
        SymbolIndexDocument symbolIndex,
        string sessionDirectory,
        string? testcaseMatrixPath = null)
    {
        var sessionId = Path.GetFileName(sessionDirectory.TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar));
        var testcaseMetadata = LoadTestcaseMatrix(testcaseMatrixPath);

        var methodHits = new Dictionary<string, (MethodIntelligenceEntry Entry, HashSet<string> TestCases)>(StringComparer.Ordinal);
        var symbolLookup = symbolIndex.Symbols
            .GroupBy(s => s.Id, StringComparer.Ordinal)
            .ToDictionary(g => g.Key, g => g.First(), StringComparer.Ordinal);

        var testcasesDir = Path.Combine(sessionDirectory, "testcases");
        if (!Directory.Exists(testcasesDir))
            return BuildMap(sessionId, symbolIndex, methodHits);

        foreach (var testcaseDir in Directory.GetDirectories(testcasesDir))
        {
            var testCaseId = Path.GetFileName(testcaseDir);
            var servicesDir = Path.Combine(testcaseDir, "services");
            if (!Directory.Exists(servicesDir))
                continue;

            foreach (var coberturaFile in Directory.GetFiles(servicesDir, "*.cobertura.xml"))
            {
                ProcessCoberturaFile(
                    repoRoot,
                    coberturaFile,
                    testCaseId,
                    symbolIndex,
                    symbolLookup,
                    methodHits);
            }
        }

        return BuildMap(sessionId, symbolIndex, methodHits, testcaseMetadata);
    }

    public void WriteOutputs(
        CoverageIntelligenceMap map,
        string sessionDirectory,
        string repoRoot)
    {
        var sessionId = map.SessionId;
        var sessionMapPath = Path.Combine(sessionDirectory, "coverage_intelligence_map.json");
        File.WriteAllText(sessionMapPath, JsonSerializer.Serialize(map, JsonOptions));

        var exportDir = Path.Combine(repoRoot, "Data", "coverage-runs", sessionId);
        Directory.CreateDirectory(exportDir);

        var matrixRows = map.Methods.Select(m => new
        {
            fullyQualifiedName = m.FullyQualifiedName,
            namespaceName = m.Namespace,
            className = m.ClassName,
            methodName = m.MethodName,
            file = m.File,
            project = m.Project,
            serviceKey = m.ServiceKey,
            projectModule = m.ProjectModule,
            businessModule = m.BusinessModule,
            testCases = m.TestCases,
            resolution = m.Resolution,
            hitLines = m.HitLines
        });

        File.WriteAllText(
            Path.Combine(exportDir, "method-coverage-matrix.json"),
            JsonSerializer.Serialize(matrixRows, JsonOptions));
    }

    private static void ProcessCoberturaFile(
        string repoRoot,
        string coberturaPath,
        string testCaseId,
        SymbolIndexDocument symbolIndex,
        Dictionary<string, SymbolEntry> symbolLookup,
        Dictionary<string, (MethodIntelligenceEntry Entry, HashSet<string> TestCases)> methodHits)
    {
        var document = XDocument.Load(coberturaPath);
        var root = document.Root;
        if (root is null)
            return;

        foreach (var package in CoberturaDocument.GetPackages(root))
        {
            var packageName = package.Attribute("name")?.Value ?? "";
            foreach (var cls in package.Elements("classes").Elements("class"))
            {
                var coberturaClass = cls.Attribute("name")?.Value ?? "";
                var fileName = cls.Attribute("filename")?.Value ?? "";
                var repoRelative = PathNormalizer.ToRepoRelative(repoRoot, fileName);
                if (ExclusionRules.ShouldExcludeFile(repoRelative))
                    continue;

                var linesElement = cls.Element("lines");
                if (linesElement is null)
                    continue;

                foreach (var line in linesElement.Elements("line"))
                {
                    var hits = int.Parse(line.Attribute("hits")?.Value ?? "0", CultureInfo.InvariantCulture);
                    if (hits <= 0)
                        continue;

                    var lineNumber = int.Parse(line.Attribute("number")?.Value ?? "0", CultureInfo.InvariantCulture);
                    var symbolId = ResolveSymbolId(symbolIndex, repoRelative, lineNumber, coberturaClass, packageName);
                    var resolution = symbolId is not null ? "roslyn" : "cobertura-fallback";

                    if (symbolId is null)
                        symbolId = $"{packageName}.{coberturaClass}:line{lineNumber}";

                    if (!methodHits.TryGetValue(symbolId, out var bucket))
                    {
                        var entry = symbolLookup.TryGetValue(symbolId, out var symbol)
                            ? new MethodIntelligenceEntry
                            {
                                FullyQualifiedName = symbol.FullyQualifiedName,
                                Namespace = symbol.Namespace,
                                ClassName = symbol.ClassName,
                                MethodName = symbol.MethodName,
                                File = symbol.File,
                                Project = symbol.Project,
                                ServiceKey = symbol.ServiceKey,
                                ProjectModule = symbol.ProjectModule,
                                BusinessModule = symbol.BusinessModule,
                                Resolution = resolution
                            }
                            : new MethodIntelligenceEntry
                            {
                                FullyQualifiedName = symbolId,
                                ClassName = coberturaClass,
                                File = repoRelative,
                                Project = packageName,
                                ServiceKey = MapPackageToServiceKey(packageName, symbolIndex),
                                Resolution = resolution
                            };

                        bucket = (entry, new HashSet<string>(StringComparer.OrdinalIgnoreCase));
                        methodHits[symbolId] = bucket;
                    }

                    bucket.TestCases.Add(testCaseId);
                    bucket.Entry.HitLines += hits;
                }
            }
        }
    }

    private static string? ResolveSymbolId(
        SymbolIndexDocument index,
        string repoRelative,
        int lineNumber,
        string coberturaClass,
        string packageName)
    {
        foreach (var key in PathNormalizer.LineMapKeys(repoRelative, lineNumber))
        {
            if (index.LineMap.TryGetValue(key, out var symbolId))
                return symbolId;
        }

        var suffix = $":{lineNumber}";
        foreach (var pair in index.LineMap)
        {
            if (pair.Key.EndsWith(suffix, StringComparison.Ordinal) &&
                pair.Key.Contains(coberturaClass, StringComparison.OrdinalIgnoreCase))
                return pair.Value;
        }

        var asyncMethod = TryExtractAsyncStateMachineMethod(coberturaClass);
        if (asyncMethod is not null)
        {
            var match = index.Symbols.FirstOrDefault(s =>
                s.MethodName.Equals(asyncMethod, StringComparison.Ordinal) &&
                (s.ClassName.Equals(ExtractOuterClassName(coberturaClass), StringComparison.Ordinal) ||
                 coberturaClass.Contains(s.ClassName, StringComparison.OrdinalIgnoreCase)));
            if (match is not null)
                return match.Id;
        }

        return index.Symbols.FirstOrDefault(s =>
            s.ClassName.Equals(coberturaClass, StringComparison.OrdinalIgnoreCase) ||
            s.FullyQualifiedName.Contains(coberturaClass, StringComparison.OrdinalIgnoreCase))?.Id;
    }

    private static string MapPackageToServiceKey(string packageName, SymbolIndexDocument index)
    {
        foreach (var project in index.Projects.Values)
        {
            if (project.AssemblyName.Equals(packageName, StringComparison.OrdinalIgnoreCase))
                return project.ServiceKey;
        }

        return packageName.ToLowerInvariant().Replace('.', '-');
    }

    private static string? TryExtractAsyncStateMachineMethod(string coberturaClass)
    {
        var marker = ".<";
        var start = coberturaClass.IndexOf(marker, StringComparison.Ordinal);
        if (start < 0)
            return null;

        var methodStart = start + marker.Length;
        var end = coberturaClass.IndexOf('>', methodStart);
        return end > methodStart ? coberturaClass[methodStart..end] : null;
    }

    private static string ExtractOuterClassName(string coberturaClass)
    {
        var marker = ".<";
        var asyncStart = coberturaClass.IndexOf(marker, StringComparison.Ordinal);
        if (asyncStart > 0)
        {
            var beforeAsync = coberturaClass[..asyncStart];
            var lastDot = beforeAsync.LastIndexOf('.');
            return lastDot >= 0 ? beforeAsync[(lastDot + 1)..] : beforeAsync;
        }

        var dot = coberturaClass.LastIndexOf('.');
        return dot > 0 ? coberturaClass[(dot + 1)..] : coberturaClass;
    }

    private static CoverageIntelligenceMap BuildMap(
        string sessionId,
        SymbolIndexDocument symbolIndex,
        Dictionary<string, (MethodIntelligenceEntry Entry, HashSet<string> TestCases)> methodHits,
        Dictionary<string, TestcaseMatrixRow>? testcaseMetadata = null)
    {
        var map = new CoverageIntelligenceMap
        {
            SessionId = sessionId,
            SymbolIndexVersion = symbolIndex.Version,
            GeneratedAt = DateTimeOffset.UtcNow
        };

        foreach (var (symbolId, bucket) in methodHits)
        {
            bucket.Entry.TestCases = bucket.TestCases.OrderBy(t => t).ToList();
            map.Methods.Add(bucket.Entry);

            var file = bucket.Entry.File;
            if (string.IsNullOrWhiteSpace(file))
                continue;

            if (!map.ByFile.TryGetValue(file, out var fileGroup))
            {
                fileGroup = new FileCoverageGroup { File = file };
                map.ByFile[file] = fileGroup;
            }

            var className = bucket.Entry.ClassName;
            var classGroup = fileGroup.Classes.FirstOrDefault(c =>
                c.ClassName.Equals(className, StringComparison.OrdinalIgnoreCase));

            if (classGroup is null)
            {
                classGroup = new ClassCoverageGroup { ClassName = className };
                fileGroup.Classes.Add(classGroup);
            }

            classGroup.Methods.Add(bucket.Entry);
        }

        if (testcaseMetadata is not null)
        {
            foreach (var method in map.Methods)
            {
                var modules = method.TestCases
                    .Select(tc => testcaseMetadata.TryGetValue(tc, out var row) ? row.Module : null)
                    .Where(m => m is not null)
                    .Distinct()
                    .ToList();

                if (modules.Count == 1 && method.BusinessModule == "General")
                    method.BusinessModule = modules[0]!;
            }
        }

        return map;
    }

    private static Dictionary<string, TestcaseMatrixRow>? LoadTestcaseMatrix(string? path)
    {
        if (path is null || !File.Exists(path))
            return null;

        using var document = JsonDocument.Parse(File.ReadAllText(path));
        if (document.RootElement.ValueKind != JsonValueKind.Array)
            return null;

        var map = new Dictionary<string, TestcaseMatrixRow>(StringComparer.OrdinalIgnoreCase);
        foreach (var row in document.RootElement.EnumerateArray())
        {
            var id = row.GetProperty("testCaseId").GetString();
            if (id is null)
                continue;

            map[id] = new TestcaseMatrixRow
            {
                Module = row.TryGetProperty("module", out var module) ? module.GetString() : null,
                Status = row.TryGetProperty("status", out var status) ? status.GetString() : null
            };
        }

        return map;
    }

    private sealed class TestcaseMatrixRow
    {
        public string? Module { get; init; }
        public string? Status { get; init; }
    }
}
