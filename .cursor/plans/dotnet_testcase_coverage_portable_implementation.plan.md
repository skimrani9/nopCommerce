---
name: Portable .NET testcase coverage implementation
overview: "Step-by-step blueprint to port the nopCommerce coverage pipeline (dotnet-coverage + TC reset windows + Roslyn method mapping) to any new .NET E2E project. Reference implementation: tools/CoverageSessionManager + tools/RoslynSymbolIndex + ui-automation hooks."
todos:
  - id: step-0-prereqs
    content: "Install dotnet-coverage, SDK, PDB build; identify web host + readiness URL + stable @TC_* tags"
    status: pending
  - id: step-1-csm-config
    content: "Copy/adapt tools/CoverageSessionManager; create coverage-services.json (services, domainFilters, resetCountersAfterSnapshot)"
    status: pending
  - id: step-2-session-lifecycle
    content: "Verify create/start/stop on new app; suite-level Cobertura with hits > 0"
    status: pending
  - id: step-3-tc-window
    content: "Wire POST /coverage/tc/start + /coverage/tc/end; enable resetCountersAfterSnapshot: true"
    status: pending
  - id: step-4-test-hooks
    content: "Add BeforeAll/Before/After/AfterAll hooks in test framework; Maven/env profile for coverage.enabled"
    status: pending
  - id: step-5-validate-artifacts
    content: "Run tagged suite; confirm testcases/TC_*/services/*.xml + testcase-matrix.json per TC"
    status: pending
  - id: step-6-roslyn-phase3
    content: "Build symbol index + map session → method-coverage-matrix.json"
    status: pending
  - id: step-7-run-script
    content: "Add one-command run script (stop conflicting containers, start CSM, run tests, Phase 3)"
    status: pending
isProject: false
---

# Portable implementation plan — .NET testcase-wise E2E coverage

**Use this document** when adopting the nopCommerce coverage flow on a **new project**.  
**Reference repo paths** below point at this implementation; replace with your app names.

| Document | Role |
|----------|------|
| **This plan** | New-project checklist (start here) |
| [DOTNET_TESTCASE_COVERAGE_SOP.md](DOTNET_TESTCASE_COVERAGE_SOP.md) | General SOP + troubleshooting |
| [nopcommerce_dotnet_coverage_tc_window.plan.md](nopcommerce_dotnet_coverage_tc_window.plan.md) | nopCommerce master plan (implemented) |
| [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md) | Phase 3 Roslyn detail |
| [Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md](../Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md) | Operator run guide |

**Validated session (reset mode):** `20260615-161638-d9a983c8` — 16/16 TCs, dashboard TCs T30001–T30004 with per-TC XML artifacts.

---

## 1. What you are building

Three phases in one pipeline:

```mermaid
flowchart LR
    subgraph P1 [Phase 1 Session]
        CSM[Coverage Session Manager Host :5055]
        DC[dotnet-coverage collect]
        App[Your .NET host process]
    end
    subgraph P2 [Phase 2 TC window]
        Hooks[Test hooks tcStart / tcEnd]
        Reset[snapshot --reset at tc/end]
        Delta[Per-TC Cobertura XML]
    end
    subgraph P3 [Phase 3 Intelligence]
        Roslyn[Roslyn symbol index]
        Matrix[method-coverage-matrix.json]
    end

    CSM --> DC --> App
    Hooks --> CSM
    Reset --> Delta
    Delta --> Roslyn
    Roslyn --> Matrix
```

| Phase | Input | Output |
|-------|--------|--------|
| **1** | `dotnet run` your web host under collect | `coverage-sessions/{id}/services/*.cobertura.xml` |
| **2** | E2E hooks around each `@TC_*` scenario | `testcases/{TC_ID}/services/*.cobertura.xml` |
| **3** | Phase 2 deltas + Roslyn index | `method-coverage-matrix.json`, `coverage_intelligence_map.json` |

---

## 2. Architecture decisions (current flow)

### 2.1 Collector: dotnet-coverage (not Coverlet for E2E)

| Test type | Collector |
|-----------|-----------|
| `dotnet test` / in-process | Coverlet |
| Browser/API E2E against **running** process | **dotnet-coverage** global tool |

Rule: the coverage tool must **launch** the process under test. It cannot attach to Docker-only or externally started hosts unless you wrap that launch.

### 2.2 TC attribution: reset window (recommended)

**Problem with start/end diff:** Late scenarios in a suite often show **delta = 0** because shared code (login, admin shell) was already warmed by earlier TCs.

**Solution (implemented):** `collection.resetCountersAfterSnapshot: true`

| Mode | tc/start | tc/end | Delta source |
|------|----------|--------|--------------|
| **Reset window** (default) | No snapshot; marker `reset-window` | `snapshot -r` | End snapshot = full TC window |
| **Legacy diff** | `snapshot` | `snapshot` | `CoberturaHitDiff(end − start)` |

Additional behavior when reset is on:

- After session start (app ready): baseline `snapshot -r` clears startup/JIT noise (`000-session-ready-baseline.cobertura.xml`).
- Only **end** snapshots stored per TC (half the snapshot I/O vs legacy).

**Trade-off:** Suite-level `services/nop-web.cobertura.xml` on stop may show **0 hits** (counters cleared). Per-TC artifacts and Phase 3 mapping are unaffected. For suite aggregates, add a final non-reset snapshot on stop (optional enhancement).

### 2.3 Monolith vs multi-service

| Pattern | Launch | Snapshot |
|---------|--------|----------|
| **Monolith** (nopCommerce) | `dotnet run --project Web.csproj` | One CLR process; domain filter at **split** time |
| **Aspire / microservices** | AppHost starts children | Per-process collect or env bridge (eShop pattern) |

Domain-aware filtering (`domainFilters` in config) limits which assemblies are **written** per TC prefix — does not skip CLR read on monolith.

---

## 3. Prerequisites checklist

Copy this table for your new project:

| Item | nopCommerce example | Your project |
|------|---------------------|--------------|
| .NET SDK | 10.0 (`global.json`) | |
| dotnet-coverage | `dotnet tool install dotnet-coverage --global` | |
| Web entry project | `src/Presentation/Nop.Web/Nop.Web.csproj` | |
| Readiness URL | `http://localhost:5000` | |
| Coverage API port | `http://127.0.0.1:5055` | |
| Test framework | Java + Cucumber (`ui-automation/`) | |
| Stable TC IDs | `@TC-NC-T31001` tags | |
| DB / infra | Postgres on `localhost:5433` | |
| PDBs | `dotnet build -c Debug` | |

---

## 4. Step-by-step implementation

### Step 0 — Spike (half day)

1. Build web project with PDBs.
2. Manual collect smoke:

   ```powershell
   dotnet-coverage collect --session-id spike-1 -o spike.cobertura.xml `
     dotnet run --project <YourWeb.csproj> --no-build
   ```

3. Hit readiness URL; stop process; confirm Cobertura has `hits > 0`.
4. While collect runs, test snapshot + reset:

   ```powershell
   dotnet-coverage snapshot spike-1 -o snap1.xml -r
   ```

5. Record P50/P95 snapshot latency (budget ~5–7s per TC end at scale).

---

### Step 1 — Copy Coverage Session Manager

**Source:** `tools/CoverageSessionManager/`

```
tools/CoverageSessionManager/
├── config/coverage-services.json      ← adapt first
├── src/
│   ├── CoverageSessionManager.Contracts/
│   ├── CoverageSessionManager.Core/
│   ├── CoverageSessionManager.Infrastructure/
│   │   ├── Collect/DotNetCoverageServices.cs    # TakeSnapshot + BuildSnapshotArguments (-r)
│   │   ├── Artifacts/CoberturaHitDiff.cs
│   │   ├── Artifacts/CoberturaPackageSplitter.cs
│   │   ├── Artifacts/TcCoverageAttribution.cs    # reset vs diff mode
│   │   └── Sessions/TcWindowOrchestrator.cs
│   ├── CoverageSessionManager.Cli/
│   └── CoverageSessionManager.Host/               # :5055
└── tests/CoverageSessionManager.Tests/
```

Add to `.gitignore`: `coverage-sessions/`

---

### Step 2 — `coverage-services.json` template

Adapt from [tools/CoverageSessionManager/config/coverage-services.json](../../tools/CoverageSessionManager/config/coverage-services.json):

```json
{
  "coverageRoot": "coverage-sessions",
  "repoRoot": "../..",
  "webProject": "src/YourApp.Web/YourApp.Web.csproj",
  "readinessUrl": "http://localhost:5000",
  "readinessTimeoutSeconds": 300,
  "buildConfiguration": "Debug",
  "hostUrl": "http://127.0.0.1:5055",
  "collection": {
    "provider": "dotnet-coverage",
    "outputFormat": "cobertura",
    "fullStackOutputFile": "services/full-stack.cobertura.xml",
    "resetCountersAfterSnapshot": true
  },
  "drain": {
    "mode": "fixed",
    "fixedSeconds": 3
  },
  "phase2": {
    "apiBaseUrl": "http://127.0.0.1:5055",
    "failOnMissingTcEnd": true
  },
  "services": [
    {
      "name": "your-web",
      "projectPath": "src/YourApp.Web/YourApp.Web.csproj",
      "artifactProjectName": "YourApp.Web",
      "required": true
    }
  ],
  "domainFilters": [
    {
      "testCasePrefix": "TC-APP-T10",
      "services": ["your-web"],
      "businessModule": "Checkout"
    }
  ],
  "defaultDomainFilter": {
    "services": ["your-web"],
    "businessModule": "General"
  }
}
```

**Field guide:**

| Field | Purpose |
|-------|---------|
| `artifactProjectName` | Must match Cobertura `<package name="...">` assembly name |
| `domainFilters[].testCasePrefix` | Longest prefix match on `testCaseId` |
| `resetCountersAfterSnapshot` | `true` = reset window; `false` = legacy start/end diff |
| `drain.fixedSeconds` | Wait before end snapshot (async in-process work) |

---

### Step 3 — HTTP API contract

Base: `http://127.0.0.1:5055`

#### Suite lifecycle

| Method | Path | When |
|--------|------|------|
| `GET` | `/health` | Preflight |
| `POST` | `/sessions` | Create session |
| `POST` | `/sessions/{id}/start` | Build + launch app under collect |
| `POST` | `/sessions/{id}/stop` | Shutdown + export matrix |
| `GET` | `/sessions/{id}/status` | Diagnostics |

#### TC window (Phase 2)

| Method | Path | When |
|--------|------|------|
| `POST` | `/coverage/tc/start` | `@Before` each `@TC_*` scenario |
| `POST` | `/coverage/tc/end` | `@After` each scenario |

**tc/start body:**

```json
{
  "sessionId": "<id>",
  "testCaseId": "TC-APP-T10001",
  "description": "Scenario title",
  "featurePath": "features/checkout.feature",
  "tags": ["@smoke"],
  "startedAtUtc": "2026-06-15T16:00:00Z"
}
```

**tc/end body:**

```json
{
  "sessionId": "<id>",
  "testCaseId": "TC-APP-T10001",
  "status": "passed",
  "finishedAtUtc": "2026-06-15T16:01:00Z"
}
```

**Reset mode server behavior:**

```
Session start → snapshot -r (clear startup)
tc/start      → register metadata only (StartSnapshot = "reset-window")
tc/end        → drain → snapshot -r → split per-TC XML
```

---

### Step 4 — Test framework hooks

**Reference:** `ui-automation/src/test/java/com/nopcommerce/automation/coverage/`

| Hook | Order | Action |
|------|-------|--------|
| `@BeforeAll` | 1 | `POST /sessions` + `POST .../start` |
| `@Before` | 5 | Resolve `@TC_*` tag → `tcStart(...)` |
| `@After` | 10 | `tcEnd(tcId, status)` after cleanup hooks |
| `@AfterAll` | 99 | `POST .../stop` |

**Maven profile pattern:**

```xml
<profile>
  <id>coverage</id>
  <properties>
    <coverage.enabled>true</coverage.enabled>
    <coverage.api.baseUrl>http://127.0.0.1:5055</coverage.api.baseUrl>
  </properties>
</profile>
```

Pass session id: `-Dcoverage.session.id=<SESSION_ID>` when using orchestration script.

**Playwright / other frameworks:** Same HTTP contract; map `test.info().title` or tags to `testCaseId`.

---

### Step 5 — Artifact layout (validate after first run)

```
coverage-sessions/{SESSION_ID}/
├── metadata.json
├── suite-summary.json
├── snapshots/
│   ├── 000-session-ready-baseline.cobertura.xml   # reset mode only
│   ├── 001-TC-APP-T10001-end-full.cobertura.xml   # end only (reset mode)
│   └── ...
├── testcases/
│   └── TC-APP-T10001/
│       ├── metadata.json
│       └── services/
│           └── your-web.cobertura.xml
├── logs/
│   └── snapshot-latency.jsonl
└── coverage_intelligence_map.json                 # Phase 3

Data/coverage-runs/{SESSION_ID}/
├── testcase-matrix.json
└── method-coverage-matrix.json
```

**Per-TC validation checklist:**

- [ ] `metadata.json` has `TcStartRegistered` + `TcEndReceived`
- [ ] `StartSnapshot` = `"reset-window"` (when reset mode on)
- [ ] `deltaLinesCovered > 0` for scenarios that hit the server
- [ ] `testcases/{id}/services/*.cobertura.xml` exists with `hits > 0`
- [ ] `snapshot-latency.jsonl` has one `end` entry per TC (no `start` in reset mode)

---

### Step 6 — One-command run script

**Reference:** `ui-automation/run-admin-coverage.ps1`

Script responsibilities:

1. Ensure database / infra reachable
2. Stop conflicting containers (if coverage must own the web process)
3. `dotnet build` CSM + Roslyn tools
4. Start CSM Host on `:5055`
5. `POST /sessions` → `start`
6. `mvn test -Pcoverage` (or your runner) with tags + `coverage.session.id`
7. `POST /sessions/{id}/stop`
8. Run Phase 3 map script
9. Cleanup processes; restore containers

---

### Step 7 — Phase 3 Roslyn mapping

**Source:** `tools/RoslynSymbolIndex/`

```powershell
# Build symbol index (once per solution change)
tools\RoslynSymbolIndex\scripts\build-symbol-index.ps1

# Map session (after Phase 2)
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1 -SessionId <SESSION_ID>
```

Outputs:

- `coverage-sessions/{id}/coverage_intelligence_map.json`
- `Data/coverage-runs/{id}/method-coverage-matrix.json`

Mapper joins **line hits** from per-TC Cobertura XML → **methods** via `symbol-index.json`.

---

## 5. Unit tests to port or re-run

| Test file | Validates |
|-----------|-----------|
| `DotNetCoverageSnapshotArgumentsTests` | `-r` flag in CLI |
| `TcCoverageAttributionTests` | Reset vs diff; zero-delta warm-up fix |
| `CoberturaHitDiffTests` | `ComputeDelta(null, end)` for reset window |
| `DomainFilterResolverTests` | Longest prefix match |
| `TcRegistrationValidatorTests` | Missing tc/end detection |

```powershell
dotnet test tools\CoverageSessionManager\tests\CoverageSessionManager.Tests\
```

---

## 6. nopCommerce reference mapping

| Concept | nopCommerce value |
|---------|-------------------|
| Web project | `src/Presentation/Nop.Web/Nop.Web.csproj` |
| Run script | `ui-automation/run-admin-coverage.ps1` |
| TC tag pattern | `@TC-NC-Txxxxx` |
| Domain prefixes | T29 login, T30 dashboard, T31 products, … |
| Validated tags run | `@AdminCategoryFlow or @AdminCustomerFlow or @AdminDashboardFlow` |
| CSM config | `tools/CoverageSessionManager/config/coverage-services.json` |

---

## 7. Troubleshooting

| Symptom | Cause | Fix |
|---------|-------|-----|
| Per-TC `deltaLinesCovered: 0` (late TCs) | Legacy diff mode | Set `resetCountersAfterSnapshot: true` |
| No per-TC XML files | Zero delta or wrong domain filter | Check end snapshot; verify `artifactProjectName` |
| Suite validation failed, per-TC OK | Reset clears counters on stop | Expected; use per-TC artifacts or add final non-reset snapshot |
| `5055` unreachable | CSM Host not running | Start Host before tests |
| Port conflict | Docker + Windows host same port | Stop container; CSM owns web process |
| Empty Phase 3 matrix row | No Cobertura for TC | Fix Phase 2 first |
| Snapshot timeout | Large monolith | Increase wait; tune drain |

---

## 8. Implementation order (summary)

1. **Spike** dotnet-coverage on your host
2. **Port CSM** + adapt `coverage-services.json`
3. **Phase 1** — session create/start/stop smoke
4. **Phase 2** — tc/start + tc/end hooks + **reset mode**
5. **Validate** per-TC XML + `testcase-matrix.json`
6. **Phase 3** — Roslyn index + map
7. **Run script** + CI artifact publish

**Estimated effort (experienced team, monolith + Cucumber):**

| Step | Effort |
|------|--------|
| CSM port + config | 1–2 days |
| Hooks + first E2E pass | 1 day |
| Reset mode + tests | 0.5 day (copy from this repo) |
| Roslyn Phase 3 | 1–2 days |
| Run script + docs | 0.5 day |

---

## 9. Document control

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-06-15 | Initial portable plan: reset window, 3-phase flow, nopCommerce reference |
