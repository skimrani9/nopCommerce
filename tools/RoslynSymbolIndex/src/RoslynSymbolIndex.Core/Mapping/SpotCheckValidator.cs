using RoslynSymbolIndex.Core.Models;

namespace RoslynSymbolIndex.Core.Mapping;

public static class SpotCheckValidator
{
  private static readonly (string TestCaseId, string[] Needles)[] DefaultSpotChecks =
  [
    ("TC-NC-T29001", ["Login", "Security", "CustomerService", "Authenticate"]),
    ("TC-NC-T31001", ["ProductService", "InsertProduct", "ProductController"]),
    ("TC-NC-T32001", ["CategoryService", "CategoryController"]),
    ("TC-NC-T34001", ["OrderService", "OrderController"]),
    ("TC-NC-T37001", ["DiscountService", "DiscountController"])
  ];

  public static IReadOnlyList<SpotCheckResult> Validate(
    CoverageIntelligenceMap map,
    IEnumerable<(string TestCaseId, string[] Needles)>? spotChecks = null)
  {
    var checks = spotChecks?.ToList() ?? DefaultSpotChecks.ToList();
    var results = new List<SpotCheckResult>();

    foreach (var (testCaseId, needles) in checks)
    {
      var matches = FindMatches(map, testCaseId, needles);
      results.Add(new SpotCheckResult
      {
        TestCaseId = testCaseId,
        Needles = needles,
        Matches = matches,
        Passed = matches.Count > 0
      });
    }

    return results;
  }

  public static List<MethodIntelligenceEntry> FindMatches(
    CoverageIntelligenceMap map,
    string testCaseId,
    IEnumerable<string> needles)
  {
    return map.Methods
      .Where(m => m.TestCases.Contains(testCaseId, StringComparer.OrdinalIgnoreCase))
      .Where(m => needles.Any(n =>
        m.FullyQualifiedName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
        m.ClassName.Contains(n, StringComparison.OrdinalIgnoreCase) ||
        m.MethodName.Contains(n, StringComparison.OrdinalIgnoreCase)))
      .ToList();
  }
}

public sealed class SpotCheckResult
{
  public required string TestCaseId { get; init; }
  public required string[] Needles { get; init; }
  public required IReadOnlyList<MethodIntelligenceEntry> Matches { get; init; }
  public bool Passed { get; init; }
}
