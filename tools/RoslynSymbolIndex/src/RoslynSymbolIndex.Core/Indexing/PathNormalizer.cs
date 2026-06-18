namespace RoslynSymbolIndex.Core.Indexing;

public static class PathNormalizer
{
    public static string ToRepoRelative(string repoRoot, string? filePath)
    {
        if (string.IsNullOrWhiteSpace(filePath))
            return string.Empty;

        var fullPath = Path.GetFullPath(filePath);
        var normalizedRoot = Path.GetFullPath(repoRoot);
        if (!normalizedRoot.EndsWith(Path.DirectorySeparatorChar))
            normalizedRoot += Path.DirectorySeparatorChar;

        if (fullPath.StartsWith(normalizedRoot, StringComparison.OrdinalIgnoreCase))
            fullPath = fullPath[normalizedRoot.Length..];

        return fullPath.Replace('\\', '/');
    }

    public static IEnumerable<string> LineMapKeys(string repoRelativePath, int lineNumber)
    {
        var normalized = repoRelativePath.Replace('\\', '/');
        yield return $"{normalized}:{lineNumber}";

        if (normalized.StartsWith("src/", StringComparison.OrdinalIgnoreCase))
            yield return normalized["src/".Length..] + ":" + lineNumber;
    }
}
