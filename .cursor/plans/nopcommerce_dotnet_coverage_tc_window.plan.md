---
name: nopCommerce dotnet-coverage TC window
overview: "End-to-end plan: run Nop.Web under dotnet-coverage collect, expose POST /coverage/tc/start and /coverage/tc/end from CoverageSessionManager, wire ui-automation Java hooks (tcStart/tcEnd), persist per-TC Cobertura with reset-window attribution (snapshot --reset) and domain-aware filtering."
todos:
  - id: p0-tooling
    content: Install dotnet-coverage global tool; spike collect + snapshot on live Nop.Web; record P50/P95 latency
    status: completed
  - id: p1-csm-foundation
    content: Scaffold tools/CoverageSessionManager — session lifecycle, launch Nop.Web under collect, Host :5055
    status: completed
  - id: p2-tc-controller
    content: CoverageController + TcWindowOrchestrator — tc/start, tc/end, InterTcGap state, CoberturaHitDiff
    status: completed
  - id: p2-domain-filter
    content: DomainAwareAssemblyFilter in coverage-services.json — TC-NC-T* prefix → assembly subsets
    status: completed
  - id: p2-reset-window
    content: "resetCountersAfterSnapshot: snapshot -r at tc/end; skip tc/start snapshot; TcCoverageAttribution + unit tests"
    status: completed
  - id: p3-java-hooks
    content: CoverageSessionClient.tcStart/tcEnd in @Before/@After; Maven -Pcoverage profile
    status: completed
  - id: p4-persist-export
    content: Save testcases/{TC}/services/*.cobertura.xml + metadata.json + Data/coverage-runs/testcase-matrix.json
    status: completed
  - id: p5-validate
    content: Run admin scenarios; validate per-TC artifacts (incl. late dashboard TCs T30001–T30004)
    status: completed
  - id: p6-phase3
    content: Roslyn map → coverage_intelligence_map.json + method-coverage-matrix.json
    status: completed
isProject: false
---

# nopCommerce — dotnet-coverage Testcase-Wise Coverage Plan

> **Porting to another project?** Start with [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md).

**Project:** [nopCommerce](src/NopCommerce.sln) + [ui-automation](ui-automation/)  
**Collector:** [dotnet-coverage](https://learn.microsoft.com/dotnet/core/additional-tools/dotnet-coverage) global tool  
**Scope:** Admin scenarios (`@TC-NC-T*`) — [run-admin-coverage.ps1](ui-automation/run-admin-coverage.ps1)  
**Related:** [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md)

**Validated session:** `20260615-161638-d9a983c8` (16 TCs, reset mode, Phase 3 map: 2319 methods).

---

## Critical rules (current implementation)

1. **Before each scenario:** `POST /coverage/tc/start` registers TC metadata. With **`resetCountersAfterSnapshot: true`** (default in config), **no start snapshot** — `StartSnapshot = "reset-window"`.

2. **After each scenario:** `POST /coverage/tc/end` → optional drain → **`dotnet-coverage snapshot -r`** → end file **is** the per-TC window. Attribution via `TcCoverageAttribution.ResolveTestCaseDelta(true, null, endPath)`.

3. **Session start:** After Nop.Web ready, baseline **`snapshot -r`** → `000-session-ready-baseline.cobertura.xml` clears startup/JIT hits.

4. **Legacy mode:** Set `resetCountersAfterSnapshot: false` to restore start/end diff (`CoberturaHitDiff(end − start)`).

5. **Inter-TC gap:** With reset mode, counters cleared at each tc/end — next TC starts from zero (no gap subtraction needed).

6. **Domain filter:** Longest `testCasePrefix` match → which assemblies written under `testcases/{id}/services/`.

7. **Suite-level caveat:** Reset mode may leave final `services/*.cobertura.xml` with 0 hits on stop. Per-TC artifacts and Phase 3 are unaffected.

---

## System overview

```mermaid
flowchart TB
    subgraph automation [ui-automation Java]
        BeforeAll[BeforeAll session start]
        Before[Before tcStart]
        Selenium[Selenium scenario]
        After[After tcEnd]
        AfterAll[AfterAll session stop]
    end

    subgraph host [CoverageSessionManager.Host :5055]
        SessionCtrl[SessionController]
        CovCtrl[CoverageController]
        TcOrch[TcWindowOrchestrator]
        Diff[CoberturaHitDiff]
        DomainFilter[DomainAwareAssemblyFilter]
    end

    subgraph collector [dotnet-coverage]
        Collect[collect session]
        Snap[snapshot API]
    end

    subgraph app [Nop.Web process]
        Kestrel[Kestrel + CLR counters]
    end

    subgraph storage [coverage-sessions]
        TCData["testcases/TC-NC-T*/services/*.xml"]
        Matrix[testcase-matrix.json]
    end

    BeforeAll --> SessionCtrl
    Before --> CovCtrl
    CovCtrl --> TcOrch
    TcOrch --> Snap
    Snap --> Collect
    Collect --> Kestrel
    Selenium --> Kestrel
    After --> CovCtrl
    TcOrch --> Diff
    Diff --> DomainFilter
    DomainFilter --> TCData
    AfterAll --> SessionCtrl
    TcOrch --> Matrix
```

---

## dotnet-coverage library usage

### Prerequisites

```powershell
dotnet tool install dotnet-coverage --global
dotnet build src/NopCommerce.sln -c Debug   # PDBs required for line mapping
```

### Suite session (once per `mvn test -Pcoverage`)

Coverage Session Manager launches and owns the collect session:

```powershell
dotnet-coverage collect --session-id {SESSION_ID} --output {sessionDir}/runtime/full-stack-live.cobertura.xml `
  dotnet run --project src/Presentation/Nop.Web/Nop.Web.csproj --no-build
```

- **One** long-lived collect session for the entire automation run.
- Nop.Web runs at `http://localhost` (matches [ui-automation qa.properties](ui-automation/src/test/resources/config/qa.properties)).
- Coverage Session Manager Host binds `http://127.0.0.1:5055`.

### Per-TC snapshots (reset window — current default)

Config: `collection.resetCountersAfterSnapshot: true` in [coverage-services.json](../../tools/CoverageSessionManager/config/coverage-services.json).

```powershell
# Session ready (once)
dotnet-coverage snapshot {SESSION_ID} -o 000-session-ready-baseline.cobertura.xml -r

# Each tc/end (not tc/start)
dotnet-coverage snapshot {SESSION_ID} -o {ordinal}-{testCaseId}-end-full.cobertura.xml -r
```

- **Reset mode:** End snapshot = per-TC coverage; no start/end diff.
- **Legacy mode:** Start + end snapshots; `CoberturaHitDiff(end − start)`.

See [TcCoverageAttribution.cs](../../tools/CoverageSessionManager/src/CoverageSessionManager.Infrastructure/Artifacts/TcCoverageAttribution.cs).

### Per-TC snapshots (legacy diff — optional)

Set `resetCountersAfterSnapshot: false`. At each `tc/start` and `tc/end`:

```powershell
dotnet-coverage snapshot {SESSION_ID} -o {path}
```

---

## TC window state machine

```mermaid
stateDiagram-v2
    [*] --> SuiteIdle
    SuiteIdle --> SuiteRunning: POST sessions/start
    SuiteRunning --> TcActive: POST tc/start
    TcActive --> InterTcGap: POST tc/end
    InterTcGap --> TcActive: POST tc/start
    InterTcGap --> SuiteRunning: drain only no TC
    TcActive --> SuiteRunning: tc/end last scenario optional
    SuiteRunning --> SuiteStopped: POST sessions/stop
    SuiteStopped --> [*]

    note right of InterTcGap
        Gap hits accumulate in CLR
        Next tc/start baseline subtracts them
    end note
```

| Phase | `activeTcId` | Snapshot on |
|-------|--------------|-------------|
| `SuiteRunning` | null | — |
| `TcActive` | current TC | start at tc/start, end at tc/end |
| `InterTcGap` | null | gap hits not written to any TC |

---

## HTTP API specification

Base URL: `http://127.0.0.1:5055`  
Session ID: created in `@BeforeAll`, passed in every request body or header `X-Coverage-Session-Id`.

### Suite lifecycle (Phase 1 foundation)

| Method | Path | When |
|--------|------|------|
| `POST` | `/sessions` | `@BeforeAll` — create session folder |
| `POST` | `/sessions/{id}/start` | `@BeforeAll` — start Nop.Web under collect |
| `POST` | `/sessions/{id}/stop` | `@AfterAll` — stop, validate TC registry, export matrix |
| `GET` | `/sessions/{id}/status` | Diagnostics |
| `GET` | `/health` | Host up |

### TC window (Phase 2 — Critical rules §1–2)

#### `POST /coverage/tc/start`

**Request body:**

```json
{
  "sessionId": "20260612-143022-a1b2c3d4",
  "testCaseId": "TC-NC-T31001",
  "description": "Create new simple product",
  "featurePath": "features/admin/admin_product_management.feature",
  "tags": ["@Administrator", "@admin-products"],
  "startedAtUtc": "2026-06-12T14:35:01.000Z"
}
```

**Server (`CoverageController` → `TcWindowOrchestrator`):**

1. Assert session `Running`.
2. Reject if `activeTcId != null` (orphan / double-start).
3. Register TC in session metadata (`tcStartRegistered: true`) — **silent TC prevention**.
4. Resolve **domain filter** from longest matching `testCasePrefix`.
5. Call dotnet-coverage **snapshot** → `{ordinal}-{testCaseId}-start-full.cobertura.xml`.
6. Set `activeTcId`, `phase = TcActive`.
7. Return `200` + `{ testCaseId, snapshotOrdinal, domainFilter }`.

#### `POST /coverage/tc/end`

**Request body:**

```json
{
  "sessionId": "20260612-143022-a1b2c3d4",
  "testCaseId": "TC-NC-T31001",
  "status": "passed",
  "finishedAtUtc": "2026-06-12T14:35:45.000Z"
}
```

**Server:**

1. Assert `activeTcId == testCaseId`.
2. **Drain** (see below) — optional poll until queue depth zero or timeout.
3. dotnet-coverage **snapshot** → `{ordinal}-{testCaseId}-end-full.cobertura.xml`.
4. `CoberturaHitDiff(end, start)` → full delta.
5. Apply **domain filter** → split only mapped assemblies.
6. Write `testcases/{testCaseId}/metadata.json` + `testcases/{testCaseId}/services/*.cobertura.xml`.
7. Update session `testCases[]` with stats; set `tcEndReceived: true`.
8. Set `activeTcId = null`, `phase = InterTcGap`.
9. Return `200` + `{ deltaLinesCovered, artifacts }`.

### Drain configuration (`coverage-services.json`)

```json
{
  "drain": {
    "mode": "fixed",
    "fixedSeconds": 3,
    "maxWaitSeconds": 30,
    "pollIntervalMs": 250
  }
}
```

| Mode | Behavior | nopCommerce note |
|------|----------|------------------|
| `fixed` | Sleep `fixedSeconds` before end snapshot | Default — scheduled tasks in-process |
| `poll` | Poll until queue depth == 0 or `maxWaitSeconds` | Use when message/work queue probe exists |
| `none` | Immediate end snapshot | Fastest; gap absorbs async bleed |

eShop reference polls RabbitMQ depth. For nopCommerce monolith, start with `fixed`; add scheduled-task probe in Phase 2.1 if needed.

---

## Domain-aware filtering (Critical rule §6)

### eShop reference (multi-process)

| TC prefix | Services snapshotted | Snapshot ops saved |
|-----------|---------------------|-------------------|
| `TC_CART_*` | basket-api, webapp, catalog-api | Skip 4 other services |
| `TC_LOGIN_*` | identity-api, webapp | Skip 5 other services |

~1000 TCs × 7 services × 2 snapshots ≈ 14,000 → filtered ≈ **6,000** (~57% reduction).

### nopCommerce (monolith — adapted model)

Single CLR process: every snapshot reads full counters. Domain-aware filtering applies to **diff computation + artifact persistence**:

| TC prefix | Assemblies written to `testcases/{id}/services/` | Rationale |
|-----------|--------------------------------------------------|-----------|
| `TC-NC-T29` | `nop-web`, `nop-services` | Login / security |
| `TC-NC-T30` | `nop-web`, `nop-web-framework` | Dashboard |
| `TC-NC-T31` | `nop-web`, `nop-services` | Product CRUD |
| `TC-NC-T32` | `nop-web`, `nop-services` | Categories |
| `TC-NC-T34` | `nop-web`, `nop-services`, `nop-data` | Orders + persistence |
| `TC-NC-T35` | `nop-web`, `nop-services` | Shipments |
| `TC-NC-T36` | `nop-web`, `nop-services` | Customers |
| `TC-NC-T37` | `nop-web`, `nop-services` | Discounts |
| `TC-NC-T38` | `nop-web`, `nop-services` | Tax |
| `TC-NC-T39` | `nop-web`, `nop-services` | Shipping config |
| `TC-NC-T40` | `nop-web`, `nop-services` | Payment config |
| *(default)* | `nop-web`, `nop-services`, `nop-web-framework` | Unmapped prefix |

**Scale math (1000 TCs):**

- Snapshot API calls: **2000** (start + end each TC) — unavoidable for TC-window isolation.
- Assembly files written: without filter ~5000; with filter ~**2400** (avg 1.2 assemblies × 2 per TC × 1000).
- M0 spike must confirm P95 snapshot latency; budget **≤ 10 min** total snapshot overhead.

Config in `tools/CoverageSessionManager/config/coverage-services.json` → `domainFilters[]` (longest prefix match).

---

## Server-side components

```
tools/CoverageSessionManager/
├── config/coverage-services.json
├── src/
│   ├── CoverageSessionManager.Contracts/
│   │   ├── ICoverageSessionClient.cs
│   │   ├── ITcWindowClient.cs          # TcStartAsync, TcEndAsync
│   │   └── TcStartRequest / TcEndRequest DTOs
│   ├── CoverageSessionManager.Core/
│   │   ├── Sessions/SessionOrchestrator.cs
│   │   └── TcWindow/TcWindowOrchestrator.cs
│   ├── CoverageSessionManager.Infrastructure/
│   │   ├── Collect/DotNetCoverageSnapshotService.cs   # wraps snapshot CLI
│   │   ├── Artifacts/CoberturaHitDiff.cs
│   │   ├── Artifacts/CoberturaPackageSplitter.cs
│   │   ├── Artifacts/DomainAwareAssemblyFilter.cs
│   │   └── Validation/TcRegistrationValidator.cs
│   └── CoverageSessionManager.Host/
│       ├── Controllers/SessionController.cs
│       └── Controllers/CoverageController.cs          # /coverage/tc/start|end
└── tests/CoverageSessionManager.Tests/
```

### `CoberturaHitDiff`

- Input: `startFullPath`, `endFullPath`
- Output: Cobertura XML, `hits = max(0, end − start)` per `(package, class, file, line)`
- Unit tests with fixture XML pairs

### `TcRegistrationValidator` (on suite stop)

- Every `tcStartRegistered` must have `tcEndReceived`
- Report `orphanStarts`, `missingEnds`, `silentTcs`
- Fail session validation when `failOnMissingTcEnd: true`

---

## Java integration (ui-automation)

### New classes

| Class | Package | Role |
|-------|---------|------|
| `CoverageSessionClient` | `com.nopcommerce.automation.coverage` | HTTP client |
| `CoverageSessionHooks` | same | Suite + scenario lifecycle |

### Client API

```java
public void tcStart(String testCaseId, String description, String featurePath, List<String> tags);
public void tcEnd(String testCaseId, String status); // passed | failed | skipped
```

### Hook wiring

| Annotation | Order | Code |
|------------|-------|------|
| `@BeforeAll` | 1 | Create session + start Nop.Web under collect |
| `@Before` | 5 | `coverageClient.tcStart(tcId, scenario.getName(), …)` |
| `@After` | 10 | `coverageClient.tcEnd(tcId, status)` — **after** MFA/CAPTCHA cleanup in [Hooks.java](ui-automation/src/test/java/com/nopcommerce/automation/steps/Hooks.java) (order 1) |
| `@AfterAll` | 99 | Stop session + validate TC registry |

**Tag resolution:** first `@TC-NC-T[0-9]+` → strip `@` → `TC-NC-T31001`.

### Maven profile ([pom.xml](ui-automation/pom.xml))

```xml
<profile>
  <id>coverage</id>
  <properties>
    <coverage.enabled>true</coverage.enabled>
    <coverage.api.baseUrl>http://127.0.0.1:5055</coverage.api.baseUrl>
  </properties>
</profile>
```

### Run command

```powershell
# Terminal 1
dotnet run --project tools/CoverageSessionManager/src/CoverageSessionManager.Host

# Terminal 2
cd ui-automation
mvn clean test -Pcoverage "-Dcucumber.filter.tags=@Administrator and not @wip"
```

**Do not** start Nop.Web separately when `-Pcoverage` is active.

---

## Saved coverage data layout

```
coverage-sessions/{SESSION_ID}/
├── metadata.json                         # suite + testCases[] + validation
├── runtime/
│   └── full-stack-live.cobertura.xml     # final flush on stop
├── snapshots/
│   ├── 001-TC-NC-T31001-start-full.cobertura.xml
│   ├── 001-TC-NC-T31001-end-full.cobertura.xml
│   └── ...
├── testcases/
│   └── TC-NC-T31001/
│       ├── metadata.json                 # per-TC stats + domainFilter
│       └── services/
│           ├── nop-web.cobertura.xml     # delta only
│           └── nop-services.cobertura.xml
├── services/                             # suite-level final split on stop
└── logs/

Data/coverage-runs/{SESSION_ID}/
└── testcase-matrix.json                  # all TC rows for reporting / Phase 3
```

**Per-TC `metadata.json` example:**

```json
{
  "testCaseId": "TC-NC-T31001",
  "description": "Create new simple product",
  "status": "passed",
  "tcStartRegistered": true,
  "tcEndReceived": true,
  "domainFilter": ["nop-web", "nop-services"],
  "deltaLinesCovered": 412,
  "deltaLineRate": 0.018,
  "startSnapshot": "snapshots/001-TC-NC-T31001-start-full.cobertura.xml",
  "endSnapshot": "snapshots/001-TC-NC-T31001-end-full.cobertura.xml"
}
```

---

## Milestones

| ID | Deliverable | Validation |
|----|-------------|------------|
| **P0** | dotnet-coverage spike on Nop.Web | Snapshot at tc/start + tc/end works; record P50/P95 ms |
| **P1** | SessionOrchestrator + Host suite endpoints | create → start → stop; `/admin` smoke hits in Cobertura |
| **P2** | `CoverageController` + `TcWindowOrchestrator` | curl tc/start + tc/end for one TC; delta XML on disk |
| **P2b** | `DomainAwareAssemblyFilter` | TC-NC-T31 delta contains catalog assemblies only |
| **P3** | Java `tcStart`/`tcEnd` + `-Pcoverage` | Full admin suite produces 60 testcase folders |
| **P4** | `testcase-matrix.json` + `TcRegistrationValidator` | Zero `missingEnds`; smoke TCs `hits > 0` |
| **P5** | USER_GUIDE + `scripts/nopcommerce-coverage-e2e.ps1` | Document Critical rules; 1000-TC scale notes |

---

## Exit criteria

- [x] Executed `@TC-NC-T*` scenarios have `testcases/{id}/` with domain-filtered Cobertura
- [x] Late-suite TCs (e.g. T30001–T30004) have `hits > 0` with reset window
- [x] `metadata.json` validation: `missingEnds` empty
- [x] `mvn test` without `-Pcoverage` unchanged
- [x] Phase 3 `method-coverage-matrix.json` produced via `run-admin-coverage.ps1`
- [ ] Suite-level `services/*.cobertura.xml` on stop with hits > 0 (optional; reset mode clears counters)

---

## Risks and mitigations

| Risk | Mitigation |
|------|------------|
| 2000 snapshot calls for 1000 TCs | M0 latency budget; domain filter reduces I/O; parallel diff optional |
| Double tc/start | Reject when `activeTcId` set |
| tc/start without tc/end | Validator on stop; `failOnMissingTcEnd` |
| nopCommerce no external queue | `drain.mode: fixed`; Phase 2.1 probe if needed |
| Monolith single-process | Filter at diff/split; document vs eShop multi-service skip |
| Port 80 conflict | Configurable `readinessUrl`; coverage host owns Nop.Web |

---

## Out of scope

- New E2E scenarios
- Roslyn method map → [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md)
- Plugin assembly coverage (32 plugins)
- CI pipeline gates
- Cumulative suite baseline snapshot model (superseded by TC window)

---

## Implementation order

1. **P0** — dotnet-coverage spike (collect + snapshot latency)
2. **P1** — `tools/CoverageSessionManager` scaffold + Nop.Web session lifecycle
3. **P2** — `CoverageController` + `TcWindowOrchestrator` + `CoberturaHitDiff`
4. **P2b** — `DomainAwareAssemblyFilter` + config
5. **P3** — Java hooks + Maven profile
6. **P4** — Persist artifacts + matrix export + validator
7. **P5** — Docs and run script

**Port C# infrastructure from eShop** `tools/CoverageSessionManager/` where applicable; replace AppHost launch with Nop.Web and cumulative snapshot with TC-window orchestrator per Critical rules above.
