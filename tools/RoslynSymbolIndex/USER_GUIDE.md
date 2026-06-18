# Roslyn Symbol Index — Phase 3

Joins Phase 2 per-testcase Cobertura deltas with Roslyn-resolved methods (namespace, class, project, business module).

## Prerequisites

- .NET SDK 10.0
- `dotnet build src/NopCommerce.sln -c Debug` (MSBuild workspace prerequisite)
- Phase 2 session with `coverage-sessions/{SESSION_ID}/testcases/TC-NC-T*/services/*.cobertura.xml`

## Workflow

```powershell
# 1. Build symbol index (after source changes)
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- index `
  --repo-root . --solution src/NopCommerce.sln `
  --out Data/symbol-index/symbol-index.json

# 2. Map a coverage session
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- map `
  --symbol-index Data/symbol-index/symbol-index.json `
  --session coverage-sessions/{SESSION_ID}

# Or one script (index + map latest session)
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1
```

## M6 spot-check

```powershell
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- spot-check `
  --session coverage-sessions/{SESSION_ID}
```

Validates `TC-NC-T29001`, `TC-NC-T31001`, `TC-NC-T34001`, `TC-NC-T37001` have expected method hits. Exit code `2` if any check fails.

## M0 spike

```powershell
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- spike --repo-root .
```

Prints `ProductService` / `ProductController` / login-related symbols.

## Outputs

| File | Location |
|------|----------|
| `symbol-index.json` | `Data/symbol-index/` |
| `coverage_intelligence_map.json` | `coverage-sessions/{SESSION_ID}/` |
| `method-coverage-matrix.json` | `Data/coverage-runs/{SESSION_ID}/` |

## Indexed projects

- `Nop.Web`, `Nop.Web.Framework`, `Nop.Services`, `Nop.Data`, `Nop.Core`
- Excludes: tests, plugins, migrations, `obj/`, `bin/`, `Nop.Web/Plugins/`

## Spot-checks (after map)

| Testcase | Expected methods |
|----------|------------------|
| `TC-NC-T29001` | Login / security / `CustomerService` |
| `TC-NC-T31001` | `ProductService.InsertProductAsync`, admin `ProductController` |
| `TC-NC-T32001` | `CategoryService`, admin `CategoryController` (partial-session proxy) |
| `TC-NC-T34001` | `OrderService`, order controllers |
| `TC-NC-T37001` | `DiscountService` |
