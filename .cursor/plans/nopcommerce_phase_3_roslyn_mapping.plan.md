---
name: nopCommerce Phase 3 Roslyn Mapping
overview: "Roslyn symbol index + coverage intelligence mapper joining Phase 2 per-TC Cobertura with method-level metadata. Implemented."
todos:
  - id: m0-msbuild-spike
    content: "M0: Spike MSBuildWorkspace on NopCommerce.sln; verify ProductService + Admin ProductController symbol extraction"
    status: completed
  - id: m1-symbol-index
    content: "M1: Implement RoslynSymbolIndex.Core (walk compilations, lineMap, exclusions) + Cli index command"
    status: completed
  - id: m2-module-overlay
    content: "M2: Add projectModule/serviceKey from coverage-services.json; businessModule from domainFilters"
    status: completed
  - id: m3-intelligence-mapper
    content: "M3: Implement CoverageIntelligenceMapper; emit coverage_intelligence_map.json + method-coverage-matrix.json"
    status: completed
  - id: m4-unit-tests
    content: "M4: RoslynSymbolIndex.Tests for line lookup, async methods, partial classes, exclusions"
    status: completed
  - id: m5-docs-script
    content: "M5: coverage-intelligence.ps1 + run-admin-coverage.ps1 Phase 3 integration"
    status: completed
  - id: m6-spot-check
    content: "M6: Validate dashboard TCs T30001–T30004 in method matrix after reset-window Phase 2"
    status: completed
isProject: false
---

# Phase 3: Roslyn Symbol Index + Coverage Intelligence Mapping (nopCommerce)

> **New project:** [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md) § Step 7

**Prerequisite:** Phase 2 complete — per-TC `testcases/TC-NC-T*/services/*.cobertura.xml` with **reset-window** or diff attribution.

**Validated:** Session `20260615-161638-d9a983c8` — 2319 methods mapped; T30001–T30004 in matrix.

**Reference (eShop):** [phase_3_roslyn_mapping_17e5ba47.plan.md](phase_3_roslyn_mapping_17e5ba47.plan.md)

---

## Goal

Implement the pipeline building on Phase 2 session artifacts:

```mermaid
flowchart TD
    subgraph buildTime [BuildTime_Index]
        Sln["src/NopCommerce.sln"] --> RoslynIdx["RoslynSymbolIndex.Cli"]
        RoslynIdx --> SymJson["Data/symbol-index/symbol-index.json"]
    end

    subgraph sessionTime [SessionTime_Phase2]
        TC["testcases/TC-NC-T*/services/*.cobertura.xml"] --> Delta["Delta lines per class"]
        Matrix["Data/coverage-runs/{id}/testcase-matrix.json"]
    end

    SymJson --> Mapper["CoverageIntelligenceMapper"]
    Delta --> Mapper
    Matrix --> Mapper
    Mapper --> Out["coverage_intelligence_map.json"]
    Mapper --> Export["Data/coverage-runs/{id}/method-coverage-matrix.json"]
```

**Exit criteria (validate against first successful Phase 2 session):**

- Symbol index covers core projects: `Nop.Web`, `Nop.Web.Framework`, `Nop.Services`, `Nop.Data`, `Nop.Core`
- Mapper resolves **line → method** via Roslyn for async/partial/generated cases
- Output includes **namespace**, **FQCN**, **project**, **serviceKey**, and **businessModule** per method
- 60 testcase rows joinable with method hits
- Spot-check: `Nop.Services.Catalog.ProductService.InsertProductAsync` (or equivalent) → `TC-NC-T31001`
- Spot-check: admin login flow methods → `TC-NC-T29001`

---

## nopCommerce vs eShop (adaptation table)

| Aspect | eShop (reference) | nopCommerce (this plan) |
|--------|-------------------|-------------------------|
| Solution input | `eShop.Web.slnf` (17 projects) | `src/NopCommerce.sln` — **filter to core + admin-relevant projects** |
| Architecture | Microservices + WebApp | Monolith layers + plugin DLLs |
| serviceKey examples | `basket-api`, `webapp` | `nop-web`, `nop-services`, `nop-web-framework` |
| businessModule source | `FUNCTIONAL_MODULES.md` | [Docs/E2E-SCENARIOS.md](Docs/E2E-SCENARIOS.md) + [nopCommerce-PRD.md](nopCommerce-PRD.md) domain modules |
| Testcase IDs | `TC_CART_001` | `TC-NC-T31001` |
| Razor scope | Blazor `.razor` components | MVC `.cshtml` views + optional `.razor` if present |
| Shared linked files | `src/Shared/` across 5 APIs | Less common; partial classes across `Nop.Web` are common |
| Python mapper baseline | `coverage_impact_mapper.py` | **None in repo** — Roslyn is first mapper (skip eShop M6 Python diff) |
| Skip projects | `eShop.AppHost` | `Nop.Tests`, `ClearPluginAssemblies`, build tools |

---

## Current state (Phase 2 baseline)

| Artifact | Producer | Role |
|----------|----------|------|
| `testcases/TC-NC-T*/services/*.cobertura.xml` | `CoberturaHitDiff` + splitter | Per-testcase delta line hits |
| `testcase-matrix.json` | `TestCaseMatrixExporter` | Testcase metadata + module from `TC-NC-T*` prefix |
| `coverage_intelligence_map.json` | — | **Does not exist yet** |

**Gap:** No Roslyn index; module only at testcase level; admin `.cshtml` views hit by coverage but not statically mapped; `Nop.Services` domain folders (Catalog, Orders, Customers, …) need `projectModule` overlay; 32 plugin projects deferred.

---

## Architecture

### Component 1 — `RoslynSymbolIndex` tool (new)

Location: `tools/RoslynSymbolIndex/` — mirror CoverageSessionManager layering:

```
RoslynSymbolIndex/
├── src/RoslynSymbolIndex.Core/     # MSBuildWorkspace, symbol extraction, exclusions, module overlay
├── src/RoslynSymbolIndex.Cli/      # dotnet run -- index / map
└── tests/RoslynSymbolIndex.Tests/
```

Register **Core + Cli** in repo solution or standalone slnx under `tools/`.

**NuGet packages** (centralize in `src/Directory.Packages.props` or local to tool):

- `Microsoft.CodeAnalysis.CSharp.Workspaces`
- `Microsoft.CodeAnalysis.Workspaces.MSBuild`
- `Microsoft.Build.Locator`

**Index input:** `src/NopCommerce.sln` with project filter matching [coverage-services.json](tools/CoverageSessionManager/config/coverage-services.json):

| Project | Index | Notes |
|---------|-------|-------|
| Nop.Web | yes | Admin area controllers, storefront controllers, views |
| Nop.Web.Framework | yes | MVC infrastructure, admin menu, filters |
| Nop.Services | yes | Business logic — primary delta target for admin E2E |
| Nop.Data | yes | EF mappings, repositories |
| Nop.Core | yes | Entities, settings, enums |
| Nop.Tests | no | Test code |
| Nop.Plugin.* (32) | **defer** | Optional Phase 3.1 — payment/shipping plugins hit by config scenarios |
| ClearPluginAssemblies | no | Build utility |

**Index algorithm:**

1. `MSBuildLocator.RegisterDefaults()` → open solution via `MSBuildWorkspace`
2. For each project compilation, walk `SyntaxTrees` (`.cs`; `.cshtml` via generated classes if included)
3. `SemanticModel.GetDeclaredSymbol()` for methods, constructors, local functions, property accessors
4. Record per symbol: `namespace`, `className`, `methodName`, `displayName`, `fullyQualifiedName`, `isAsync`, `filePath`, `startLine`/`endLine`, `projectName`
5. Build **`lineMap`**: `"filePath:lineNumber" → symbolId` (prefer innermost symbol on overlap)
6. Apply exclusion rules:
   - `Migrations/`, `FluentMigrator` generated
   - `obj/`, `bin/`, `*.g.cs`, `*.Designer.cs`
   - `Nop.Web/Plugins/**` copied plugin outputs (index source plugins separately in 3.1)
7. Handle **`partial class`** across files — merge symbol spans; lineMap resolves to declaring partial when possible

**Module overlay** (two layers):

| Layer | Source | Example |
|-------|--------|---------|
| `projectModule` | Project / folder heuristic | `Nop.Services` + `Catalog/` → `Catalog` |
| `serviceKey` | `coverage-services.json` `services[]` | `nop-services` |
| `businessModule` | Path + namespace hints mapped to E2E modules | `Areas/Admin/Controllers/ProductController` → `Product Management` (31) |

**Reuse testcase-side module mapping** from Phase 2 `TestCaseMatrixExporter.ModuleByPrefix` (`TC-NC-T31` → Product Management). Index stores **code-side** module separately.

**Output:** `Data/symbol-index/symbol-index.json` (rebuild on source changes; embed `gitCommit` + `generatedAt`).

Proposed schema (nopCommerce example):

```json
{
  "version": "1.0",
  "generatedAt": "...",
  "gitCommit": "...",
  "solutionFilter": "src/NopCommerce.sln",
  "stats": { "projects": 5, "files": 4200, "methods": 18500 },
  "projects": {
    "Nop.Services": {
      "serviceKey": "nop-services",
      "projectModule": "Services",
      "assemblyName": "Nop.Services"
    },
    "Nop.Web": {
      "serviceKey": "nop-web",
      "projectModule": "Web",
      "assemblyName": "Nop.Web"
    }
  },
  "symbols": [
    {
      "id": "Nop.Services.Catalog.ProductService.InsertProductAsync",
      "namespace": "Nop.Services.Catalog",
      "className": "ProductService",
      "methodName": "InsertProductAsync",
      "fullyQualifiedName": "Nop.Services.Catalog.ProductService.InsertProductAsync",
      "file": "src/Libraries/Nop.Services/Catalog/ProductService.cs",
      "startLine": 680,
      "endLine": 720,
      "project": "Nop.Services",
      "serviceKey": "nop-services",
      "projectModule": "Catalog",
      "businessModule": "Product Management",
      "isAsync": true
    }
  ],
  "lineMap": {
    "src/Libraries/Nop.Services/Catalog/ProductService.cs:685": "Nop.Services.Catalog.ProductService.InsertProductAsync"
  }
}
```

**businessModule overlay rules (initial):**

| Path / namespace pattern | businessModule |
|--------------------------|----------------|
| `Nop.Services.Catalog.*`, admin `ProductController`, `CategoryController` | Catalog / Product / Category (31–32) |
| `Nop.Services.Orders.*`, `OrderController` | Order Management (34) |
| `Nop.Services.Shipping.*`, shipment controllers | Shipment / Shipping (35, 39) |
| `Nop.Services.Customers.*`, `CustomerController` | Customer Management (36) |
| `Nop.Services.Discounts.*` | Discount (37) |
| `Nop.Services.Tax.*` | Tax (38) |
| `Nop.Services.Payments.*` | Payment (40) |
| `Areas/Admin/Controllers/SecurityController`, login | Admin Login (29) |
| `Areas/Admin/Controllers/HomeController` (dashboard) | Admin Dashboard (30) |

Refine using [nopCommerce-PRD.md](nopCommerce-PRD.md) § domain modules (`Nop.Core/Domain/*`).

---

### Component 2 — `CoverageIntelligenceMapper`

Location: `tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Core/` + CLI subcommand `map`.

**Inputs:**

- `--symbol-index Data/symbol-index/symbol-index.json`
- `--session coverage-sessions/{sessionId}`
- Optional `--matrix Data/coverage-runs/{sessionId}/testcase-matrix.json`

**Processing:**

1. For each `testcases/TC-NC-T*/services/*.xml`, parse Cobertura delta lines (`hits > 0`)
2. Normalize file paths to repo-relative (handle Windows vs Cobertura path separators)
3. Lookup `lineMap` → symbol
4. Fallback: Cobertura class name + `"resolution": "cobertura-fallback"`
5. Aggregate: `symbolId → set<testCaseId>`
6. Join testcase metadata from matrix (module, scenario, status)

**Attribute hit to project:** match Cobertura `<package name>` / assembly to `serviceKey` from index (`Nop.Services` package → `nop-services`).

**Outputs:**

| File | Location | Purpose |
|------|----------|---------|
| `coverage_intelligence_map.json` | `{sessionDir}/` | Method → testcases, by file/class |
| `method-coverage-matrix.json` | `Data/coverage-runs/{sessionId}/` | Flat rows for analytics |

Enriched method entry:

```json
{
  "fullyQualifiedName": "Nop.Services.Catalog.ProductService.InsertProductAsync",
  "namespace": "Nop.Services.Catalog",
  "className": "ProductService",
  "methodName": "InsertProductAsync",
  "file": "src/Libraries/Nop.Services/Catalog/ProductService.cs",
  "project": "Nop.Services",
  "serviceKey": "nop-services",
  "projectModule": "Catalog",
  "businessModule": "Product Management",
  "testCases": ["TC-NC-T31001"],
  "resolution": "roslyn"
}
```

Nested `coverage.byFile` structure for downstream tooling (same shape as eShop impact map).

---

### Component 3 — Workflow integration

**Manual (Phase 3 initial):**

```powershell
# 1. Build index (after code changes or weekly)
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- index `
  --repo-root . --solution src/NopCommerce.sln `
  --out Data/symbol-index/symbol-index.json

# 2. Map a session (post mvn test -Pcoverage)
dotnet run --project tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- map `
  --symbol-index Data/symbol-index/symbol-index.json `
  --session coverage-sessions/{SESSION_ID}
```

**Optional hook:** After `StopAsync` in `CoverageSessionOrchestrator`, invoke mapper if `symbol-index.json` exists (`phase3.autoMap: true` in `coverage-services.json`). Defer if it adds suite-stop latency.

---

## Milestones

| ID | Deliverable | Validation |
|----|-------------|------------|
| **M0 Spike** | Open `NopCommerce.sln`; index `ProductService.cs` + `Areas/Admin/Controllers/ProductController.cs` | Console prints FQN + line range for create/edit product methods |
| **M1 Core index** | Full core solution index + exclusions + `symbol-index.json` writer | Index contains admin controllers; excludes `Migrations/` |
| **M2 Module overlay** | `projectModule`, `serviceKey`, `businessModule` hints | `ProductService` symbols have `businessModule: Product Management` |
| **M3 Mapper** | Cobertura delta → Roslyn line lookup → testcase aggregation | Session spot-checks pass (see below) |
| **M4 Tests** | Unit tests: lineMap, async state machine → parent method, partial classes, exclusions | `RoslynSymbolIndex.Tests` green |
| **M5 Docs + script** | USER_GUIDE Phase 3; `scripts/coverage-intelligence.ps1` | Reviewer runs index + map without Agent |
| **M6 Spot-check report** | Document method ↔ testcase mappings for smoke scenarios | See spot-check table |

**M6 spot-check table (required validations):**

| Testcase | Expected code touchpoints |
|----------|---------------------------|
| `TC-NC-T29001` | Admin login / authentication services, `CustomerService`, security controllers |
| `TC-NC-T31001` | `ProductService.InsertProductAsync`, admin `ProductController.Create` |
| `TC-NC-T34001` | `OrderService`, admin order list controller |
| `TC-NC-T37001` | `DiscountService`, discount admin controller |

---

## Key design decisions

1. **C# mapper only** — no Python baseline in this repo; port eShop `CoverageIntelligenceMapper` directly.
2. **Pre-built index** — session-independent; rebuild on source change, not every E2E run (~5 core projects, acceptable index time).
3. **Line-based join** — fixes async state machines (`<InsertProductAsync>d__N` / `MoveNext`) without regex repair.
4. **Core projects first** — plugins indexed in Phase 3.1 when payment/shipping plugin deltas needed.
5. **`NopCommerce.sln` filtered** — exclude test/build/plugin noise from initial index; expand incrementally.
6. **Monolith attribution** — all layers share one process; Cobertura package name disambiguates `Nop.Web` vs `Nop.Services` hits.

---

## Risks and mitigations

| Risk | Mitigation |
|------|------------|
| MSBuildWorkspace fails on .NET 10 | M0 spike; pin Roslyn packages; `dotnet build src/NopCommerce.sln` prerequisite |
| Large solution index time | Filter to 5 core projects; defer plugins |
| `.cshtml` not in compilation | Map via generated `.cs` or controller actions only; views as cobertura-fallback |
| Partial class line skew | Prefer method declaration spans; fallback to cobertura-fallback |
| Plugin code in `Nop.Web/Plugins/` at runtime | Exclude copied outputs from index; index plugin source csproj in 3.1 |
| FluentMigrator / generated code noise | Exclusion engine |
| Index staleness | Embed `gitCommit`; warn if index older than session |
| Cumulative deltas attribute shared warm-up code | Document; Phase 3 reports union of testcases per method (correct semantics) |

---

## Out of scope (Phase 3)

- Plugin indexing (32 plugins) — Phase 3.1 optional
- `X-Test-Case-Id` HTTP middleware
- OpenTelemetry span enrichment
- CI workflow gates / ReportGenerator HTML
- Replacing Phase 2 collection (`CoberturaHitDiff`, Java hooks)
- Storefront module businessModule mapping (no storefront E2E yet)

---

## Suggested implementation order

1. M0 spike → M1 index writer → M2 module overlay
2. M3 mapper + session validation on first Phase 2 session
3. M4 tests → M6 spot-check report
4. M5 docs + optional orchestrator auto-map hook

**Port C# from eShop:** `tools/RoslynSymbolIndex/` — replace solution filter, module overlay, and spot-check validations for nopCommerce domains.
