using RoslynSymbolIndex.Core.Mapping;
using RoslynSymbolIndex.Core.Models;
using Xunit;

namespace RoslynSymbolIndex.Tests;

public class SpotCheckValidatorTests
{
    private static readonly (string TestCaseId, string[] Needles)[] SpotChecks =
    [
        ("TC-NC-T29001", ["Login", "Security", "CustomerService", "Authenticate"]),
        ("TC-NC-T31001", ["ProductService", "InsertProduct", "ProductController"]),
        ("TC-NC-T34001", ["OrderService", "OrderController"]),
        ("TC-NC-T37001", ["DiscountService", "DiscountController"])
    ];

    [Fact]
    public void FindMatches_FlagsExpectedMethodsForSpotChecks()
    {
        var map = new CoverageIntelligenceMap
        {
            Methods =
            [
                Method("Nop.Services.Catalog.ProductService.InsertProductAsync", "TC-NC-T31001"),
                Method("Nop.Web.Areas.Admin.Controllers.SecurityController.Login", "TC-NC-T29001"),
                Method("Nop.Services.Orders.OrderService.GetOrderByIdAsync", "TC-NC-T34001"),
                Method("Nop.Services.Discounts.DiscountService.GetAllDiscountsAsync", "TC-NC-T37001")
            ]
        };

        foreach (var (testCaseId, needles) in SpotChecks)
        {
            var matches = SpotCheckValidator.FindMatches(map, testCaseId, needles);
            Assert.NotEmpty(matches);
        }
    }

    private static MethodIntelligenceEntry Method(string fqn, string testCaseId) => new()
    {
        FullyQualifiedName = fqn,
        ClassName = fqn.Split('.')[^2],
        MethodName = fqn.Split('.')[^1],
        TestCases = [testCaseId]
    };
}
