using System.Text.Json;
using Microsoft.Build.Locator;
using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp.Syntax;
using Microsoft.CodeAnalysis.MSBuild;
using RoslynSymbolIndex.Core.Models;

namespace RoslynSymbolIndex.Core.Indexing;

public sealed class SymbolIndexBuilder
{
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };

    public async Task<SymbolIndexDocument> BuildAsync(
        string repoRoot,
        string solutionRelativePath,
        string outputPath,
        string? coverageServicesJsonPath = null,
        CancellationToken cancellationToken = default)
    {
        if (!MSBuildLocator.IsRegistered)
        {
            RegisterMsBuild();
            MSBuildLocator.RegisterDefaults();
        }

        var solutionPath = Path.GetFullPath(Path.Combine(repoRoot, solutionRelativePath));
        var serviceMappings = ModuleOverlay.LoadServiceMappings(
            coverageServicesJsonPath ?? Path.Combine(repoRoot, "tools", "CoverageSessionManager", "config", "coverage-services.json"));

        var document = new SymbolIndexDocument
        {
            GeneratedAt = DateTimeOffset.UtcNow,
            GitCommit = TryGetGitCommit(repoRoot),
            SolutionFilter = solutionRelativePath.Replace('\\', '/')
        };

        using var workspace = MSBuildWorkspace.Create();
        var solution = await workspace.OpenSolutionAsync(solutionPath, cancellationToken: cancellationToken);

        var indexedFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (var project in solution.Projects.Where(p => ExclusionRules.ShouldIndexProject(p.Name)))
        {
            cancellationToken.ThrowIfCancellationRequested();
            var compilation = await project.GetCompilationAsync(cancellationToken)
                              ?? throw new InvalidOperationException($"No compilation for {project.Name}");

            var serviceKey = serviceMappings.TryGetValue(project.Name, out var mapping)
                ? mapping.Name
                : project.Name.ToLowerInvariant().Replace('.', '-');

            document.Projects[project.Name] = new ProjectIndexMetadata
            {
                ServiceKey = serviceKey,
                ProjectModule = ModuleOverlay.ResolveProjectModule(project.Name, null, null),
                AssemblyName = project.Name
            };

            foreach (var tree in compilation.SyntaxTrees)
            {
                if (tree.FilePath is null || ExclusionRules.ShouldExcludeFile(tree.FilePath))
                    continue;

                var repoRelative = PathNormalizer.ToRepoRelative(repoRoot, tree.FilePath);
                indexedFiles.Add(repoRelative);

                var semanticModel = compilation.GetSemanticModel(tree);
                var root = await tree.GetRootAsync(cancellationToken);

                foreach (var node in root.DescendantNodes())
                {
                    if (node is not BaseMethodDeclarationSyntax methodDecl)
                        continue;

                    var symbol = semanticModel.GetDeclaredSymbol(methodDecl) as IMethodSymbol;
                    if (symbol is null || symbol.MethodKind == MethodKind.AnonymousFunction)
                        continue;

                    AddSymbol(document, symbol, methodDecl, repoRelative, project.Name, serviceKey);
                }

                foreach (var propertyDecl in root.DescendantNodes().OfType<PropertyDeclarationSyntax>())
                {
                    var propertySymbol = semanticModel.GetDeclaredSymbol(propertyDecl) as IPropertySymbol;
                    if (propertySymbol is null)
                        continue;

                    if (propertySymbol.GetMethod is not null)
                        AddSymbolFromMethodSymbol(document, propertySymbol.GetMethod, repoRelative, project.Name, serviceKey);

                    if (propertySymbol.SetMethod is not null)
                        AddSymbolFromMethodSymbol(document, propertySymbol.SetMethod, repoRelative, project.Name, serviceKey);
                }
            }
        }

        document.Stats = new IndexStats
        {
            Projects = document.Projects.Count,
            Files = indexedFiles.Count,
            Methods = document.Symbols.Count
        };

        Directory.CreateDirectory(Path.GetDirectoryName(outputPath)!);
        await File.WriteAllTextAsync(outputPath, JsonSerializer.Serialize(document, JsonOptions), cancellationToken);

        return document;
    }

    private static void AddSymbol(
        SymbolIndexDocument document,
        IMethodSymbol symbol,
        BaseMethodDeclarationSyntax methodDecl,
        string repoRelativeFile,
        string projectName,
        string serviceKey)
    {
        var lineSpan = methodDecl.GetLocation().GetLineSpan();
        var startLine = lineSpan.StartLinePosition.Line + 1;
        var endLine = lineSpan.EndLinePosition.Line + 1;
        var ns = symbol.ContainingNamespace?.ToDisplayString() ?? "";
        var className = symbol.ContainingType?.Name ?? "";
        var id = SymbolIdFormatter.Format(symbol);

        var entry = new SymbolEntry
        {
            Id = id,
            Namespace = ns,
            ClassName = className,
            MethodName = symbol.Name,
            FullyQualifiedName = id,
            File = repoRelativeFile,
            StartLine = startLine,
            EndLine = endLine,
            Project = projectName,
            ServiceKey = serviceKey,
            ProjectModule = ModuleOverlay.ResolveProjectModule(projectName, repoRelativeFile, ns),
            BusinessModule = ModuleOverlay.ResolveBusinessModule(repoRelativeFile, ns, className),
            IsAsync = symbol.IsAsync
        };

        document.Symbols.Add(entry);
        MapLines(document, repoRelativeFile, startLine, endLine, id, endLine - startLine);
    }

    private static void AddSymbolFromMethodSymbol(
        SymbolIndexDocument document,
        IMethodSymbol symbol,
        string repoRelativeFile,
        string projectName,
        string serviceKey)
    {
        var location = symbol.Locations.FirstOrDefault();
        if (location is null || !location.IsInSource)
            return;

        var lineSpan = location.GetLineSpan();
        var startLine = lineSpan.StartLinePosition.Line + 1;
        var endLine = lineSpan.EndLinePosition.Line + 1;
        var ns = symbol.ContainingNamespace?.ToDisplayString() ?? "";
        var className = symbol.ContainingType?.Name ?? "";
        var id = SymbolIdFormatter.Format(symbol);

        document.Symbols.Add(new SymbolEntry
        {
            Id = id,
            Namespace = ns,
            ClassName = className,
            MethodName = symbol.Name,
            FullyQualifiedName = id,
            File = repoRelativeFile,
            StartLine = startLine,
            EndLine = endLine,
            Project = projectName,
            ServiceKey = serviceKey,
            ProjectModule = ModuleOverlay.ResolveProjectModule(projectName, repoRelativeFile, ns),
            BusinessModule = ModuleOverlay.ResolveBusinessModule(repoRelativeFile, ns, className),
            IsAsync = symbol.IsAsync
        });

        MapLines(document, repoRelativeFile, startLine, endLine, id, endLine - startLine);
    }

    private static void MapLines(
        SymbolIndexDocument document,
        string repoRelativeFile,
        int startLine,
        int endLine,
        string symbolId,
        int spanLength)
    {
        for (var line = startLine; line <= endLine; line++)
        {
            foreach (var key in PathNormalizer.LineMapKeys(repoRelativeFile, line))
            {
                if (document.LineMap.TryGetValue(key, out var existing))
                {
                    if (!ShouldReplaceLineMapEntry(document, existing, symbolId, spanLength))
                        continue;
                }

                document.LineMap[key] = symbolId;
            }
        }
    }

    private static bool ShouldReplaceLineMapEntry(
        SymbolIndexDocument document,
        string existingSymbolId,
        string candidateSymbolId,
        int candidateSpanLength)
    {
        if (existingSymbolId.Equals(candidateSymbolId, StringComparison.Ordinal))
            return true;

        var existing = document.Symbols.FirstOrDefault(s => s.Id == existingSymbolId);
        if (existing is null)
            return true;

        var existingSpan = existing.EndLine - existing.StartLine;
        return LineMapPolicy.ShouldPreferCandidate(candidateSpanLength, existingSpan);
    }

    private static void RegisterMsBuild()
    {
        var dotnetRoot = Environment.GetEnvironmentVariable("DOTNET_ROOT");
        if (string.IsNullOrWhiteSpace(dotnetRoot))
        {
            var userDotnet = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.UserProfile), ".dotnet");
            if (Directory.Exists(userDotnet))
                dotnetRoot = userDotnet;
        }

        if (string.IsNullOrWhiteSpace(dotnetRoot))
            return;

        var sdkRoot = Path.Combine(dotnetRoot, "sdk");
        if (!Directory.Exists(sdkRoot))
            return;

        var latestSdk = Directory.GetDirectories(sdkRoot)
            .OrderByDescending(path => path, StringComparer.OrdinalIgnoreCase)
            .FirstOrDefault();

        if (latestSdk is not null)
            MSBuildLocator.RegisterMSBuildPath(latestSdk);
    }

    private static string? TryGetGitCommit(string repoRoot)
    {
        try
        {
            using var process = System.Diagnostics.Process.Start(new System.Diagnostics.ProcessStartInfo
            {
                FileName = "git",
                Arguments = "rev-parse HEAD",
                WorkingDirectory = repoRoot,
                RedirectStandardOutput = true,
                UseShellExecute = false,
                CreateNoWindow = true
            });

            if (process is null)
                return null;

            var output = process.StandardOutput.ReadToEnd().Trim();
            process.WaitForExit(5000);
            return string.IsNullOrWhiteSpace(output) ? null : output;
        }
        catch
        {
            return null;
        }
    }
}
