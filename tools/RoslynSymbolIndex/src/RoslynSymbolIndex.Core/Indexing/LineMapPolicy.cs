namespace RoslynSymbolIndex.Core.Indexing;

public static class LineMapPolicy
{
  public static bool ShouldPreferCandidate(int candidateSpanLength, int existingSpanLength) =>
    candidateSpanLength < existingSpanLength;
}
