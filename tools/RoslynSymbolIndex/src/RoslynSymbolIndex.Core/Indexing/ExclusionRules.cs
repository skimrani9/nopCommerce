namespace RoslynSymbolIndex.Core.Indexing;

public static class ExclusionRules
{
    private static readonly string[] ExcludedPathSegments = [
        $"{Path.DirectorySeparatorChar}Migrations{Path.DirectorySeparatorChar}",
        $"{Path.AltDirectorySeparatorChar}Migrations{Path.AltDirectorySeparatorChar}",
        $"{Path.DirectorySeparatorChar}obj{Path.DirectorySeparatorChar}",
        $"{Path.AltDirectorySeparatorChar}obj{Path.AltDirectorySeparatorChar}",
        $"{Path.DirectorySeparatorChar}bin{Path.DirectorySeparatorChar}",
        $"{Path.AltDirectorySeparatorChar}bin{Path.AltDirectorySeparatorChar}",
        $"{Path.DirectorySeparatorChar}Plugins{Path.DirectorySeparatorChar}",
        $"{Path.AltDirectorySeparatorChar}Plugins{Path.AltDirectorySeparatorChar}"
    ];

    private static readonly string[] ExcludedFileSuffixes = [
        ".g.cs",
        ".Designer.cs",
        ".generated.cs"
    ];

    public static bool ShouldExcludeFile(string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return true;

        var normalized = filePath.Replace('\\', '/');
        if (ExcludedPathSegments.Any(segment => filePath.Contains(segment, StringComparison.OrdinalIgnoreCase)
                                                || normalized.Contains(segment.Replace('\\', '/'), StringComparison.OrdinalIgnoreCase)))
            return true;

        if (ExcludedFileSuffixes.Any(suffix => filePath.EndsWith(suffix, StringComparison.OrdinalIgnoreCase)))
            return true;

        if (normalized.Contains("/Nop.Tests/", StringComparison.OrdinalIgnoreCase))
            return true;

        if (normalized.Contains("ClearPluginAssemblies", StringComparison.OrdinalIgnoreCase))
            return true;

        if (normalized.Contains("/Nop.Plugin.", StringComparison.OrdinalIgnoreCase))
            return true;

        return false;
    }

    public static bool ShouldIndexProject(string projectName)
    {
        return projectName is "Nop.Web" or "Nop.Web.Framework" or "Nop.Services" or "Nop.Data" or "Nop.Core";
    }
}
