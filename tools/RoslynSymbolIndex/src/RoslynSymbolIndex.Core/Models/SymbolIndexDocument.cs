namespace RoslynSymbolIndex.Core.Models;

public sealed class SymbolIndexDocument
{
    public string Version { get; set; } = "1.0";
    public DateTimeOffset GeneratedAt { get; set; }
    public string? GitCommit { get; set; }
    public string SolutionFilter { get; set; } = "";
    public IndexStats Stats { get; set; } = new();
    public Dictionary<string, ProjectIndexMetadata> Projects { get; set; } = new();
    public List<SymbolEntry> Symbols { get; set; } = [];
    public Dictionary<string, string> LineMap { get; set; } = new();
}

public sealed class IndexStats
{
    public int Projects { get; set; }
    public int Files { get; set; }
    public int Methods { get; set; }
}

public sealed class ProjectIndexMetadata
{
    public string ServiceKey { get; set; } = "";
    public string ProjectModule { get; set; } = "";
    public string AssemblyName { get; set; } = "";
}

public sealed class SymbolEntry
{
    public required string Id { get; set; }
    public required string Namespace { get; set; }
    public required string ClassName { get; set; }
    public required string MethodName { get; set; }
    public required string FullyQualifiedName { get; set; }
    public required string File { get; set; }
    public int StartLine { get; set; }
    public int EndLine { get; set; }
    public required string Project { get; set; }
    public string ServiceKey { get; set; } = "";
    public string ProjectModule { get; set; } = "";
    public string BusinessModule { get; set; } = "";
    public bool IsAsync { get; set; }
}

public sealed class CoverageIntelligenceMap
{
    public string SessionId { get; set; } = "";
    public string SymbolIndexVersion { get; set; } = "";
    public DateTimeOffset GeneratedAt { get; set; }
    public Dictionary<string, FileCoverageGroup> ByFile { get; set; } = new();
    public List<MethodIntelligenceEntry> Methods { get; set; } = [];
}

public sealed class FileCoverageGroup
{
    public required string File { get; set; }
    public List<ClassCoverageGroup> Classes { get; set; } = [];
}

public sealed class ClassCoverageGroup
{
    public required string ClassName { get; set; }
    public List<MethodIntelligenceEntry> Methods { get; set; } = [];
}

public sealed class MethodIntelligenceEntry
{
    public required string FullyQualifiedName { get; set; }
    public string Namespace { get; set; } = "";
    public string ClassName { get; set; } = "";
    public string MethodName { get; set; } = "";
    public string File { get; set; } = "";
    public string Project { get; set; } = "";
    public string ServiceKey { get; set; } = "";
    public string ProjectModule { get; set; } = "";
    public string BusinessModule { get; set; } = "";
    public List<string> TestCases { get; set; } = [];
    public string Resolution { get; set; } = "roslyn";
    public int HitLines { get; set; }
}
