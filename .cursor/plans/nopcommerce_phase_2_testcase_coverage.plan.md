---
name: nopCommerce Phase 2 testcase coverage
overview: "Per-TC window coverage with reset-window attribution (snapshot --reset at tc/end): Java hooks call POST /coverage/tc/start and POST /coverage/tc/end; server persists isolated per-TC Cobertura with domain-aware assembly filtering."
todos:
  - id: m0-snapshot-spike
    content: Spike dotnet-coverage snapshot at tc/end during live Nop.Web collect; measure snapshot latency
    status: completed
  - id: m1-tc-window-orchestrator
    content: "TcWindowOrchestrator: register TC, reset or start/end snapshots, CoberturaHitDiff / TcCoverageAttribution"
    status: completed
  - id: m2-domain-aware-filter
    content: "DomainAwareAssemblyFilter from TC prefix → nop-web/nop-services subsets; config in coverage-services.json"
    status: completed
  - id: m2b-reset-window
    content: "resetCountersAfterSnapshot + snapshot -r; session baseline reset; unit tests"
    status: completed
  - id: m3-coverage-controller
    content: "CoverageController POST /coverage/tc/start + /coverage/tc/end; optional drain polling"
    status: completed
  - id: m4-java-hooks
    content: "CoverageSessionClient.tcStart/tcEnd; @Before/@After hooks; Maven -Pcoverage profile"
    status: completed
  - id: m5-validation
    content: "Validate TC windows; silent-TC detection; testcase-matrix.json export"
    status: completed
  - id: m6-docs
    content: run-admin-coverage.ps1 + portable implementation plan
    status: completed
isProject: false
---

# Phase 2: TC-window coverage (nopCommerce ui-automation + Coverage Session Manager)

> **New project?** [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md)  
> **Canonical nopCommerce plan:** [nopcommerce_dotnet_coverage_tc_window.plan.md](nopcommerce_dotnet_coverage_tc_window.plan.md)

**Prerequisite:** [nopcommerce_coverage.plan.md](nopcommerce_coverage.plan.md) Phase 1 complete (Nop.Web running under `dotnet-coverage collect`).

**Design choice:** This plan **replaces** the cumulative snapshot/diff model in [phase_2_testcase_coverage_07918e86.plan.md](phase_2_testcase_coverage_07918e86.plan.md) (eShop). Each TC gets an explicit server-confirmed **start** and **end** window instead of subtracting from a rolling suite baseline.

---

## Goal

When you run `mvn clean test -Pcoverage` in [ui-automation](ui-automation/):

1. **One** coverage-backed Nop.Web session for the full suite (no per-scenario process restart).
2. **Before** each `@TC-NC-T*` scenario: hook calls `POST /coverage/tc/start` → server registers TC metadata + **CLR baseline snapshot**.
3. Scenario executes (Selenium).
4. **After** scenario: hook calls `POST /coverage/tc/end` → server **drains** → **`snapshot --reset`** → per-TC Cobertura XML (reset mode) or diff end−start (legacy mode).
5. On suite end: stop Nop.Web, export `testcase-matrix.json`, validate all registered TCs received `tc/end`.

**Attribution modes** (`collection.resetCountersAfterSnapshot`):

| Mode | tc/start | tc/end | Delta |
|------|----------|--------|-------|
| **Reset** (default) | Register only | `snapshot -r` | End file = TC window |
| **Legacy diff** | `snapshot` | `snapshot` | `end − start` |

Reset mode fixes **zero-delta late TCs** (e.g. dashboard T30001–T30004 after category/customer flows).

**Why TC window (vs cumulative suite snapshot)**

| Cumulative snapshot (old) | TC window (this plan) |
|---------------------------|----------------------|
| Delta = snapshotₙ − snapshotₙ₋₁ | Per-TC window via reset or end−start |
| Later TCs inherit prior TC residue | Reset mode isolates each TC |
| Silent TCs found post-run | Silent TCs caught at `tc/start` registration |

---

## TC window lifecycle

```mermaid
sequenceDiagram
    participant Hook as Java_Hooks
    participant API as CoverageController
    participant Orch as TcWindowOrchestrator
    participant CLR as dotnet_coverage_CLR

    Note over Orch: Suite running, Nop.Web under collect

    Hook->>API: POST /coverage/tc/start TC-NC-T31001
    API->>Orch: RegisterTc + set activeTc
    Orch->>CLR: Snapshot S_start
    Note over Orch: Baseline for TC31001

    Hook->>Hook: Selenium scenario runs

    Hook->>API: POST /coverage/tc/end TC-NC-T31001 passed
    API->>Orch: Optional drain then snapshot S_end
    Orch->>CLR: Snapshot S_end
    Orch->>Orch: delta = S_end - S_start domain-filtered
    Orch->>Orch: write testcases/TC-NC-T31001/
    Orch->>Orch: activeTc = null INTER_TC_GAP

    Note over Orch: Background scheduled tasks may run GAP hits discarded

    Hook->>API: POST /coverage/tc/start TC-NC-T31002
    Orch->>CLR: Snapshot S_start2 includes GAP hits in baseline
    Note over Orch: GAP not in TC31002 delta because subtracted at start
```

**Inter-TC gap rule:** After `tc/end`, server sets `activeTcId = null` and `phase = InterTcGap`. CLR counters continue accumulating. Next `tc/start` snapshot becomes the new baseline — gap hits are **subtracted out** of the next TC's delta, never attributed to it.

---

## HTTP API

New controller in `CoverageSessionManager.Host`: `CoverageController` (or route group `/coverage`).

Session context: `sessionId` in body or header `X-Coverage-Session-Id` (set once in `@BeforeAll`).

### `POST /coverage/tc/start`

**Request:**

```json
{
  "sessionId": "20260612-143022-a1b2c3d4",
  "testCaseId": "TC-NC-T31001",
  "description": "Create new simple product",
  "featurePath": "features/admin/admin_product_management.feature",
  "tags": ["@Administrator", "@admin-products", "@smoke"],
  "startedAtUtc": "2026-06-12T14:35:01Z"
}
```

**Server actions (reset mode — default):**

1. Validate session `Running`; reject if another TC is active.
2. Register TC in `metadata.json` — **silent TC prevention**.
3. Set `activeTcId`, `phase = TcActive`. **No CLR snapshot**; `StartSnapshot = "reset-window"`.
4. Return `202 Accepted` with `{ testCaseId, snapshotOrdinal, domainFilter }`.

**Server actions (legacy diff — `resetCountersAfterSnapshot: false`):**

1–3 as above, plus CLR snapshot → `snapshots/{ordinal}-{testCaseId}-start-full.cobertura.xml`.

### `POST /coverage/tc/end`

**Request:**

```json
{
  "sessionId": "20260612-143022-a1b2c3d4",
  "testCaseId": "TC-NC-T31001",
  "status": "passed",
  "finishedAtUtc": "2026-06-12T14:35:45Z"
}
```

**Server actions:**

1. Validate `activeTcId` matches `testCaseId`.
2. **Optional drain** (see § Drain).
3. Take **end CLR snapshot** with `-r` if reset mode → `snapshots/{ordinal}-{testCaseId}-end-full.cobertura.xml`.
4. `TcCoverageAttribution.ResolveTestCaseDelta(...)` → delta document.
5. Apply **domain-aware assembly filter** → split only relevant services.
6. Write `testcases/{testCaseId}/services/*.cobertura.xml`.
7. Update TC entry; set `activeTcId = null`, `phase = InterTcGap`.
8. Return `200` with `{ "deltaLinesCovered", "artifacts" }`.

### Existing suite endpoints (Phase 1)

| Endpoint | Role in Phase 2 |
|----------|-----------------|
| `POST /sessions` + `start` | `@BeforeAll` — start Nop.Web under collect |
| `POST /sessions/{id}/stop` | `@AfterAll` — validate all registered TCs closed |
| `GET /sessions/{id}/status` | Includes `activeTcId`, `phase`, `registeredTcCount` |

**Removed / not used:** `POST /sessions/{id}/baseline` (suite-level), `POST /sessions/{id}/snapshot` (cumulative). TC start snapshot replaces per-TC baseline.

---

## Domain-aware assembly filtering (scale: 1000+ TCs)

In eShop (multi-process), domain-aware snapshotting **skips snapshotting irrelevant services** — e.g. `TC_CART_*` only snapshots `basket-api`, `webapp`, `catalog-api` (3 of 7 processes), cutting snapshot ops ~57%.

**nopCommerce is a monolith** — one CLR process, one snapshot call reads all assemblies. Domain-aware filtering applies to **diff computation + artifact write**, not separate process snapshots:

| Step | Without filter | With domain filter |
|------|----------------|-------------------|
| CLR snapshot | Full process (required) | Full process (required) |
| Diff + split + disk write | All 5 assemblies × 2 snapshots/TC | Only mapped assemblies per TC prefix |

For **60 TCs today:** 120 snapshots, filter reduces **written** artifacts from ~600 files to ~240 (2 assemblies × 60 TCs typical).

For **1000 TCs:** 2000 snapshot API calls. Target: filter keeps split/write under ~10 min overhead (measure in M0 spike). If snapshot API itself is bottleneck, add `snapshotMode: counters-only` config (dotnet-coverage fast path if available).

### `coverage-services.json` — `domainFilters`

```json
{
  "domainFilters": [
    {
      "testCasePrefix": "TC-NC-T29",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Admin Login & Security"
    },
    {
      "testCasePrefix": "TC-NC-T30",
      "services": ["nop-web", "nop-web-framework"],
      "businessModule": "Admin Dashboard"
    },
    {
      "testCasePrefix": "TC-NC-T31",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Product Management"
    },
    {
      "testCasePrefix": "TC-NC-T32",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Category Management"
    },
    {
      "testCasePrefix": "TC-NC-T34",
      "services": ["nop-web", "nop-services", "nop-data"],
      "businessModule": "Order Management"
    },
    {
      "testCasePrefix": "TC-NC-T35",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Shipment Management"
    },
    {
      "testCasePrefix": "TC-NC-T36",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Customer Management"
    },
    {
      "testCasePrefix": "TC-NC-T37",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Discount Management"
    },
    {
      "testCasePrefix": "TC-NC-T38",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Tax Configuration"
    },
    {
      "testCasePrefix": "TC-NC-T39",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Shipping Configuration"
    },
    {
      "testCasePrefix": "TC-NC-T40",
      "services": ["nop-web", "nop-services"],
      "businessModule": "Payment Configuration"
    }
  ],
  "defaultDomainFilter": {
    "services": ["nop-web", "nop-services", "nop-web-framework"]
  }
}
```

Longest prefix match wins (`TC-NC-T31001` → `TC-NC-T31` rule).

---

## Drain (post-scenario, before end snapshot)

eShop reference: poll message queue until depth zero.

**nopCommerce:** no RabbitMQ workers — scheduled tasks and event consumers run **in-process** on the same Kestrel host.

| Strategy | Config | Use when |
|----------|--------|----------|
| Fixed delay | `drain.fixedSeconds` (default `3`) | Simple default |
| Scheduled-task poll | `drain.pollScheduledTasks: true` | Poll admin `/ScheduleTask/RunNow` queue or internal `ITaskScheduler` pending count if exposed |
| Zero drain | `drain.mode: none` | Fast runs; accept minor post-scenario attribution bleed into gap (not next TC) |

Drain runs only on `tc/end`, never on `tc/start`.

---

## Server-side components (C#)

| Component | Responsibility |
|-----------|----------------|
| `TcWindowOrchestrator` | TC registration, active TC state, InterTcGap phase, start/end snapshot orchestration |
| `TcCoverageAttribution` | Reset vs diff delta resolution |
| `DotNetCoverageSnapshotService` | `BuildSnapshotArguments` with optional `-r` |
| `DomainAwareAssemblyFilter` | Resolve services[] from TC prefix; filter diff packages before split |
| `CoberturaPackageSplitter` | Write only filtered assemblies to `testcases/{id}/services/` |
| `TcRegistrationValidator` | On suite stop: every `tc/start` has matching `tc/end`; flag orphans / silent TCs |
| `TestCaseMatrixExporter` | `Data/coverage-runs/{sessionId}/testcase-matrix.json` |

**Extend `SessionMetadataDocument`:**

```json
{
  "phase": "TcActive | InterTcGap | Running | Stopped",
  "activeTcId": "TC-NC-T31001",
  "testCases": [{
    "id": "TC-NC-T31001",
    "description": "Create new simple product",
    "status": "passed",
    "tcStartRegistered": true,
    "tcEndReceived": true,
    "startedAtUtc": "...",
    "finishedAtUtc": "...",
    "startSnapshot": "reset-window",
    "endSnapshot": "snapshots/001-TC-NC-T31001-end-full.cobertura.xml",
    "domainFilter": ["nop-web", "nop-services"],
    "deltaLinesCovered": 412,
    "deltaLineRate": 0.018,
    "artifacts": { "nop-services": "testcases/TC-NC-T31001/services/nop-services.cobertura.xml" }
  }],
  "validation": {
    "orphanStarts": [],
    "missingEnds": [],
    "silentTcs": []
  }
}
```

---

## Java hooks (ui-automation)

New package: `com.nopcommerce.automation.coverage`

### `CoverageSessionClient`

```java
void tcStart(String testCaseId, String description, String featurePath, List<String> tags);
void tcEnd(String testCaseId, String status);  // passed | failed | skipped
```

Wraps `POST /coverage/tc/start` and `POST /coverage/tc/end`.

### Hook wiring

| Hook | Order | Action |
|------|-------|--------|
| `@BeforeAll` | 1 | `POST /sessions` + `start`; store `sessionId` |
| `@Before` | 5 | Resolve `@TC-NC-T[0-9]+`; `tcStart(tcId, scenario.getName(), …)` |
| `@After` | 10 | `tcEnd(tcId, status)` — **after** MFA/CAPTCHA cleanup (order 1 in Hooks.java) |
| `@AfterAll` | 99 | `POST stop`; fail if `missingEnds` non-empty when `coverage.failOnMissingTcEnd=true` |

**Minimal change from cumulative model:** replace `takeSnapshot(tcId)` with `tcStart` in `@Before` and `tcEnd` in `@After`.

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

### Run workflow

```powershell
# Terminal 1
dotnet run --project tools/CoverageSessionManager/src/CoverageSessionManager.Host

# Terminal 2
cd ui-automation
mvn clean test -Pcoverage "-Dcucumber.filter.tags=@Administrator and not @wip"
```

---

## Artifact layout

```
coverage-sessions/{sessionId}/
├── metadata.json
├── services/                                    # final suite-level (on stop)
├── snapshots/
│   ├── 000-session-ready-baseline.cobertura.xml   # reset mode
│   ├── 001-TC-NC-T31001-end-full.cobertura.xml    # end only (reset mode)
│   └── ...
├── testcases/
│   └── TC-NC-T31001/
│       ├── metadata.json
│       └── services/
│           ├── nop-web.cobertura.xml            # delta only, domain-filtered
│           └── nop-services.cobertura.xml
└── logs/

Data/coverage-runs/{sessionId}/
└── testcase-matrix.json
```

---

## Milestones and validation

| Milestone | Deliverable | Validation |
|-----------|-------------|------------|
| **M0 Spike** | Snapshot latency at tc/start + tc/end on live Nop.Web | P50/P95 ms per snapshot; estimate 2000-call budget for 1000 TCs |
| **M1 TC window** | `TcWindowOrchestrator` + diff(end−start) + gap state | Unit tests: gap hits not in next TC delta |
| **M2 Domain filter** | Prefix → assembly map + filtered split | TC-NC-T31 delta XML contains Catalog assemblies only |
| **M3 Controller** | `/coverage/tc/start` + `/coverage/tc/end` + drain | curl lifecycle for one TC |
| **M4 Java hooks** | `tcStart`/`tcEnd` + `-Pcoverage` | 60 TC folders after full admin suite |
| **M5 Validation** | `TcRegistrationValidator` on stop | `missingEnds` empty; smoke TCs have `hits > 0` |
| **M6 Docs** | USER_GUIDE TC window section + script | Reviewer runs without Agent |

**Exit criteria (60 scenarios):**

- [ ] Every executed `@TC-NC-T*` has `tcStartRegistered` + `tcEndReceived` in metadata
- [ ] `TC-NC-T29001` and `TC-NC-T31001` deltas have `hits > 0` in `nop-services`
- [ ] Inter-TC gap: manually verify scheduled-task noise between TCs does not inflate next TC delta
- [ ] `testcase-matrix.json` lists 60 rows with module, status, `deltaLineRate`
- [ ] Default `mvn test` without `-Pcoverage` unchanged

**Spot-check code paths:**

- `TC-NC-T31001` → `Nop.Services.Catalog.ProductService` methods in delta
- `TC-NC-T29001` → authentication / customer login pipeline in delta

---

## Risks and mitigations

| Risk | Mitigation |
|------|------------|
| 2× snapshot calls per TC vs cumulative model | Domain filter reduces write cost; M0 latency budget |
| `tc/start` without `tc/end` (hung scenario) | Timeout watchdog; `@AfterAll` flags orphan; `failOnMissingTcEnd` |
| Double `tc/start` without end | Reject second start while `activeTcId` set |
| nopCommerce no message queue for drain | Fixed delay + optional scheduled-task poll |
| Monolith can't skip process snapshot | Filter at diff/split layer; document vs eShop multi-process |
| MFA/CAPTCHA cleanup after scenario | `tcEnd` hook order 10, cleanup order 1 — cleanup runs first, then end snapshot captures restored state |

---

## Out of scope (Phase 2)

- Roslyn method mapping → [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md)
- New E2E scenarios
- Plugin assembly filtering (Phase 2.1)
- `X-Test-Case-Id` HTTP middleware
- CI pipeline integration

---

## Implementation order

1. M0 spike (snapshot latency)
2. M1 `TcWindowOrchestrator` + `CoberturaHitDiff(end−start)` + gap state machine
3. M2 `DomainAwareAssemblyFilter`
4. M3 `CoverageController` + drain
5. M4 Java `tcStart`/`tcEnd` + Maven profile
6. M5 validation + M6 docs

**Port from eShop:** `CoberturaHitDiff`, `CoberturaPackageSplitter`, Host infrastructure — **replace** cumulative `SnapshotTestCaseAsync` with `TcWindowOrchestrator`.
