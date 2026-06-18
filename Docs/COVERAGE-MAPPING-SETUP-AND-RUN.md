# Coverage Mapping — Setup and Run Guide

**Phases:** Session coverage → Per-testcase deltas → Roslyn method mapping  
**Related docs:** [.NET Project Setup](./DOTNET-PROJECT-SETUP-AND-FEATURES.md) · [UI Automation Setup](./UI-AUTOMATION-SETUP.md)

---

## 1. Overview

This repo implements a three-phase coverage pipeline that links **UI test execution** to **C# method-level coverage intelligence**.

```mermaid
flowchart LR
    subgraph phase1 [Phase 1 - Session]
        CSM[Coverage Session Manager]
        DC[dotnet-coverage]
        NopWeb[Nop.Web]
    end
    subgraph phase2 [Phase 2 - Testcase window]
        Hooks[Cucumber Hooks]
        TCStart[tc/start snapshot]
        TCEnd[tc/end delta]
    end
    subgraph phase3 [Phase 3 - Roslyn map]
        Index[symbol-index.json]
        Map[coverage_intelligence_map.json]
        Matrix[method-coverage-matrix.json]
    end

    CSM --> DC --> NopWeb
    Hooks --> TCStart --> TCEnd
    TCEnd --> Map
    Index --> Map
    Map --> Matrix
```

| Phase | What it produces | Primary tool |
|-------|------------------|--------------|
| **1** | Suite-level Cobertura per assembly | Coverage Session Manager CLI |
| **2** | Per-testcase Cobertura deltas | CSM Host + UI automation hooks |
| **3** | Method-level coverage matrix | Roslyn Symbol Index |

---

## 2. Prerequisites

Install all of the following before running the full pipeline:

| Tool | Install / verify |
|------|------------------|
| .NET SDK 10.0 | `dotnet --version` → 10.0.x (see `global.json`) |
| dotnet-coverage | `dotnet tool install dotnet-coverage --global` |
| Java 21 + Maven | For Phase 2 E2E (see [UI-AUTOMATION-SETUP.md](./UI-AUTOMATION-SETUP.md)) |
| WSL + Docker | Postgres on `localhost:5433` for Windows Nop.Web coverage |
| Python 3 | Optional; CAPTCHA disable for login tests |

Build the solution once (PDBs required for line mapping):

```powershell
dotnet build src\NopCommerce.sln -c Debug
```

Build coverage tools:

```powershell
dotnet build tools\CoverageSessionManager\CoverageSessionManager.sln -c Release
dotnet build tools\RoslynSymbolIndex\RoslynSymbolIndex.sln -c Release
```

---

## 3. Important constraints

### Docker vs Windows Nop.Web

`dotnet-coverage` can only instrument a process **it launches**. It cannot attach to nopCommerce running inside a Docker container.

For coverage runs:

1. **Stop** the Docker web container: `wsl docker stop nopcommerce`
2. Let CSM start **Windows Nop.Web** on `http://localhost:5000`
3. After the run, restart Docker: `wsl docker start nopcommerce`

### Database connectivity

Windows Nop.Web must reach the same database as your installed store:

- `ensure-postgres-for-coverage.ps1` publishes Postgres to `localhost:5433`
- `sync-windows-appsettings.ps1` copies connection settings from the Docker container

### Testcase tags

Phase 2 requires each scenario to carry an `@TC-NC-Txxxxx` tag. Hooks call `POST /coverage/tc/start` and `POST /coverage/tc/end` around each tagged scenario.

---

## 4. Phase 1 — Session-level coverage (smoke)

Use when you only need **aggregate** Cobertura after exercising the app (no per-testcase split).

### One-shot smoke (45 seconds)

```powershell
tools\CoverageSessionManager\scripts\nopcommerce-coverage-smoke.ps1 -DurationSeconds 45
```

Browse `http://localhost:5000/admin` during the wait window.

### Manual lifecycle

```powershell
cd tools\CoverageSessionManager

dotnet run --project src\CoverageSessionManager.Cli -- create
# Note SESSION_ID from output

dotnet run --project src\CoverageSessionManager.Cli -- start --session-id <SESSION_ID>
# Exercise the app at http://localhost:5000

dotnet run --project src\CoverageSessionManager.Cli -- stop --session-id <SESSION_ID>
dotnet run --project src\CoverageSessionManager.Cli -- validate --session-id <SESSION_ID>
```

### CLI commands

| Command | Description |
|---------|-------------|
| `create [--label <text>]` | Create session folder and acquire lock |
| `start --session-id <id>` | Build solution, launch Nop.Web under collect |
| `stop --session-id <id>` | Shutdown, split artifacts, validate |
| `status --session-id <id>` | Session status |
| `validate --session-id <id>` | Required services must have `hits > 0` |
| `cleanup [--force]` | Remove stale `.active-session.lock` |
| `run --duration-seconds <n>` | create → start → wait → stop → validate |

### Phase 1 artifacts

```
coverage-sessions/{SESSION_ID}/
├── metadata.json
├── services/
│   ├── full-stack.cobertura.xml
│   ├── nop-web.cobertura.xml
│   ├── nop-services.cobertura.xml
│   ├── nop-web-framework.cobertura.xml
│   ├── nop-data.cobertura.xml      (optional)
│   └── nop-core.cobertura.xml      (optional)
├── logs/
│   ├── session.log
│   └── nop-web.stderr.log
└── runtime/
    └── processes.json
```

**Success criteria:** exit code `0`; `nop-web`, `nop-services`, and `nop-web-framework` Cobertura files exist with at least one line where `hits > 0`.

---

## 5. Phase 2 — Per-testcase coverage (E2E)

### TC window rules (reset mode — default)

Config: `collection.resetCountersAfterSnapshot: true` in `tools/CoverageSessionManager/config/coverage-services.json`.

1. Session start → baseline `snapshot --reset` (clear startup hits)
2. `@Before` → `POST /coverage/tc/start` → register TC only (`StartSnapshot: "reset-window"`)
3. `@After` → `POST /coverage/tc/end` → drain → **`snapshot --reset`** → per-TC Cobertura XML
4. Do **not** start Nop.Web manually when running coverage E2E

**Legacy diff mode:** Set `resetCountersAfterSnapshot: false` for start/end snapshot diff (may yield zero delta on late-suite TCs).

### Recommended: one-command run

```powershell
cd ui-automation
.\run-admin-coverage.ps1
```

Equivalent entry point:

```powershell
tools\CoverageSessionManager\scripts\nopcommerce-coverage-e2e.ps1
```

### Manual two-terminal run

**Terminal 1 — Start CSM Host (`:5055`):**

```powershell
cd tools\CoverageSessionManager
dotnet run --project src\CoverageSessionManager.Host\CoverageSessionManager.Host.csproj
```

**Terminal 2 — Run tests:**

```powershell
cd ui-automation
mvn test -Padmin-all-coverage "-Dcucumber.filter.tags=@admin and not @wip" "-Dbase.url=http://localhost:5000"
```

Or with the helper script:

```powershell
cd ui-automation
.\run-admin-tests.ps1 -Coverage
```

### HTTP API (CSM Host)

| Method | Path | Purpose |
|--------|------|---------|
| GET | `/health` | Host readiness |
| POST | `/sessions` | Create session |
| POST | `/sessions/{id}/start` | Build and launch Nop.Web under collect |
| POST | `/sessions/{id}/stop` | Stop and collect final artifacts |
| POST | `/coverage/tc/start` | Begin testcase window (baseline snapshot) |
| POST | `/coverage/tc/end` | End testcase window (delta Cobertura) |

Configuration: `tools/CoverageSessionManager/config/coverage-services.json`

### Domain filters (per module)

Testcase IDs map to business modules and assembly subsets:

| Prefix | Business module | Services |
|--------|-----------------|----------|
| `TC-NC-T29` | Admin Login & Security | nop-web, nop-services |
| `TC-NC-T30` | Admin Dashboard | nop-web, nop-web-framework |
| `TC-NC-T31` | Product Management | nop-web, nop-services |
| `TC-NC-T32` | Category Management | nop-web, nop-services |
| `TC-NC-T34` | Order Management | nop-web, nop-services, nop-data |
| `TC-NC-T35` | Shipment Management | nop-web, nop-services |
| `TC-NC-T36` | Customer Management | nop-web, nop-services |
| `TC-NC-T37` | Discount Management | nop-web, nop-services |
| `TC-NC-T38` | Tax Configuration | nop-web, nop-services |
| `TC-NC-T39` | Shipping Configuration | nop-web, nop-services |
| `TC-NC-T40` | Payment Configuration | nop-web, nop-services |

### Phase 2 artifacts

```
coverage-sessions/{SESSION_ID}/
├── snapshots/
│   ├── 001-TC-NC-T32001-start-full.cobertura.xml
│   └── 001-TC-NC-T32001-end-full.cobertura.xml
├── testcases/
│   └── TC-NC-T32001/
│       ├── metadata.json
│       └── services/
│           ├── nop-web.cobertura.xml
│           └── nop-services.cobertura.xml
├── suite-summary.json
└── logs/
    └── snapshot-latency.jsonl

Data/coverage-runs/{SESSION_ID}/
└── testcase-matrix.json
```

### testcase-matrix.json

Aggregated per-testcase summary written after the session. Example fields:

```json
{
  "testCaseId": "TC-NC-T32001",
  "module": "Category Management",
  "scenarioName": "Create root category",
  "status": "passed",
  "deltaLinesCovered": 9146,
  "domainFilter": ["nop-web", "nop-services"],
  "artifacts": {
    "nop-web": "testcases/TC-NC-T32001/services/nop-web.cobertura.xml"
  }
}
```

### Phase 2 validation

- `POST /coverage/tc/start` returns **202 Accepted** with `domainFilter` and `snapshotOrdinal`
- Every `@TC-NC-T*` scenario should produce a `testcases/{id}/` folder with delta Cobertura
- With `-Pcoverage` profile, `coverage.failOnMissingTcEnd=true` fails the suite if any TC is missing `tc/end`

---

## 6. Phase 3 — Roslyn coverage mapping

Phase 3 joins Phase 2 per-testcase Cobertura deltas with a **Roslyn symbol index** to produce method-level coverage intelligence.

### Prerequisites

- Phase 2 session with `testcases/TC-NC-T*/services/*.cobertura.xml`
- `dotnet build src/NopCommerce.sln -c Debug` completed
- Symbol index built (or let the script build it)

### One-script workflow (recommended)

```powershell
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1 -SessionId <SESSION_ID>
```

Without `-SessionId`, the script picks the latest folder under `coverage-sessions/`.

Skip re-indexing when source has not changed:

```powershell
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1 -SessionId <SESSION_ID> -SkipIndex
```

`run-admin-coverage.ps1` runs Phase 3 automatically unless `-SkipPhase3` is passed.

### Manual CLI workflow

**Step 1 — Build symbol index** (after source changes):

```powershell
dotnet run --project tools\RoslynSymbolIndex\src\RoslynSymbolIndex.Cli `
  -- index `
  --repo-root . `
  --solution src/NopCommerce.sln `
  --out Data/symbol-index/symbol-index.json
```

**Step 2 — Map a coverage session:**

```powershell
dotnet run --project tools\RoslynSymbolIndex\src\RoslynSymbolIndex.Cli `
  -- map `
  --repo-root . `
  --symbol-index Data/symbol-index/symbol-index.json `
  --session coverage-sessions/<SESSION_ID>
```

### Indexed projects

- `Nop.Web`, `Nop.Web.Framework`, `Nop.Services`, `Nop.Data`, `Nop.Core`
- Excludes: tests, plugins, migrations, `obj/`, `bin/`, `Nop.Web/Plugins/`

### Phase 3 outputs

| File | Location | Description |
|------|----------|-------------|
| `symbol-index.json` | `Data/symbol-index/` | Roslyn-resolved methods (namespace, class, project, module) |
| `coverage_intelligence_map.json` | `coverage-sessions/{SESSION_ID}/` | Session-level method coverage map |
| `method-coverage-matrix.json` | `Data/coverage-runs/{SESSION_ID}/` | Testcase × method coverage matrix |

### Spot-checks after mapping

| Testcase | Expected covered methods |
|----------|--------------------------|
| `TC-NC-T29001` | Login / security / `CustomerService` |
| `TC-NC-T31001` | `ProductService.InsertProductAsync`, admin `ProductController` |
| `TC-NC-T34001` | `OrderService`, order controllers |
| `TC-NC-T37001` | `DiscountService` |

---

## 7. End-to-end quick start

Complete pipeline from zero to method matrix:

```powershell
# 1. Prerequisites
dotnet tool install dotnet-coverage --global
dotnet build src\NopCommerce.sln -c Debug

# 2. Configure UI test credentials (see UI-AUTOMATION-SETUP.md)
#    ui-automation\src\test\resources\config\local.properties

# 3. Run coverage + mapping (default: 5 testcases across admin modules)
cd ui-automation
.\run-admin-coverage.ps1

# 4. Inspect outputs (SESSION_ID printed at end of run)
# coverage-sessions\<SESSION_ID>\
# Data\coverage-runs\<SESSION_ID>\testcase-matrix.json
# Data\coverage-runs\<SESSION_ID>\method-coverage-matrix.json
```

Run all admin scenarios with mapping:

```powershell
.\run-admin-coverage.ps1 -AllTests -FailOnTestFailure
```

Re-map an existing session without re-running tests:

```powershell
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1 -SessionId 20260612-102946-20ae1743
```

---

## 8. Troubleshooting

| Issue | Resolution |
|-------|------------|
| Zero hits in Cobertura | Ensure app was exercised; check `nop-web.stderr.log`; verify PDBs with `-p:CollectCoverage=true` build |
| CSM Host unhealthy | Port 5055 blocked; kill stale `CoverageSessionManager.Host` processes |
| `No session id provided` (Phase 3) | Pass `-SessionId` or ensure `coverage-sessions/` has a completed session |
| Postgres connection failed | Run `ensure-postgres-for-coverage.ps1`; verify `localhost:5433` |
| `tc/start` skipped | Scenario missing `@TC-NC-T*` tag |
| Empty `method-coverage-matrix.json` | Rebuild symbol index; confirm `testcases/*/services/*.xml` have hits |
| Port 5000 conflict | Stop manual `dotnet run` instances before coverage |
| Docker web still running | `wsl docker stop nopcommerce` before CSM start |

### Cleanup stale sessions

```powershell
cd tools\CoverageSessionManager
dotnet run --project src\CoverageSessionManager.Cli -- cleanup --force
```

### P0 spike (snapshot latency)

```powershell
tools\CoverageSessionManager\scripts\p0-spike.ps1
```

Records snapshot latency samples to `snapshot-latency.json` with P50/P95 metrics.

---

## 9. Configuration reference

Primary config file: `tools/CoverageSessionManager/config/coverage-services.json`

| Setting | Default | Purpose |
|---------|---------|---------|
| `readinessUrl` | `http://localhost:5000` | Nop.Web health check |
| `hostUrl` | `http://127.0.0.1:5055` | CSM REST API |
| `buildConfiguration` | `Debug` | Solution build config |
| `phase3.symbolIndexPath` | `Data/symbol-index/symbol-index.json` | Roslyn index location |
| `drain.fixedSeconds` | `3` | Wait before end snapshot |

---

## 10. Further reading

| Document | Location |
|----------|----------|
| CSM user guide | `tools/CoverageSessionManager/USER_GUIDE.md` |
| Roslyn index guide | `tools/RoslynSymbolIndex/USER_GUIDE.md` |
| Coverage SOP | `.cursor/plans/DOTNET_TESTCASE_COVERAGE_SOP.md` |
