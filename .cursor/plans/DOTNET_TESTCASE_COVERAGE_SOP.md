# Standard Operating Procedure: Testcase-Wise Code Coverage for .NET Applications

**Document type:** SOP (Standard Operating Procedure)  
**Audience:** QA, automation engineers, .NET developers  
**Scope:** Any .NET solution that runs as one or more **out-of-process** services (Aspire AppHost, microservices, workers) exercised by automated tests (Cucumber/Serenity, Playwright, REST clients, etc.)  
**Reference implementation:** nopCommerce — `tools/CoverageSessionManager/`, `tools/RoslynSymbolIndex/`, `ui-automation/`  
**Portable checklist:** [.cursor/plans/dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md)

---

## 1. Purpose

This SOP defines how to collect **per-testcase code coverage** for a .NET application under test:

| Level | What you get | When to use |
|-------|----------------|-------------|
| **Session (suite)** | One coverage run for the whole test suite | Smoke, CI gate, “did we hit the API at all?” |
| **Testcase (scenario)** | Cobertura **delta** per test ID (`TC_*`) | Trace which scenario touched which code |
| **Intelligence (optional)** | Line → method/class/module mapping | Reporting, gap analysis, audit |

The goal is **one long-lived application session** during E2E, with **snapshots after each testcase**—not restarting the stack per scenario.

---

## 2. Coverage model (know your layer)

```mermaid
flowchart LR
    subgraph inProcess [In-process]
        UT[dotnet test / xUnit]
        WAF[WebApplicationFactory]
    end

    subgraph outOfProcess [Out-of-process - E2E target]
        AH[AppHost / Kestrel / workers]
        SVC[APIs + background services]
    end

    UT --> CoverletBuild[Coverlet MSBuild]
    WAF --> CoverletBuild
    AH --> DotNetCov[dotnet-coverage collect]
    SVC --> DotNetCov
```

| Test type | Processes under test | Recommended collector |
|-----------|----------------------|------------------------|
| Unit / integration in `dotnet test` | Test host + SUT in same or child process | **Coverlet** (`coverlet.msbuild` or `coverlet.collector`) |
| E2E against running URLs (browser, HTTP) | AppHost + multiple .NET child processes | **dotnet-coverage** (global tool) |
| Mixed repo | Both | Coverlet for test projects; dotnet-coverage for live stack |

**Rule:** `dotnet test` + Coverlet does **not** measure code executed only inside separately launched Aspire/service processes. For testcase-wise E2E coverage, use **dotnet-coverage** with snapshot/diff (Phase 2 pattern).

---

## 3. Prerequisites (any application)

### 3.1 Tooling

| Item | Command / notes |
|------|-----------------|
| .NET SDK | Match app `global.json` (e.g. .NET 10) |
| **dotnet-coverage** | `dotnet tool install dotnet-coverage --global` |
| Docker | If AppHost brings infra (DB, cache, messaging) |
| Build with PDBs | Debug or Release with debug symbols for line mapping |

### 3.2 Application readiness checklist

Before adopting this SOP on a **new** app, confirm:

- [ ] **Orchestrator entry point** identified (e.g. `*.AppHost.csproj`, single web host, or documented `dotnet run` command).
- [ ] **Readiness URL** defined (HTTP 200 when stack is up).
- [ ] **Executable projects** listed (APIs, web, workers)—not test projects or class libraries only.
- [ ] **Stable testcase IDs** in automation (`@TC_*` tags, `[Category("TC_...")]`, or equivalent).
- [ ] **Ports documented** (app vs coverage API host must not collide).
- [ ] **One session at a time** policy (no parallel coverage sessions on same machine).

### 3.3 Optional (Phase 3 intelligence)

- [ ] Solution filter or `.sln` for Roslyn symbol index
- [ ] `coverage-services.json` (or equivalent) maps service keys → project paths

---

## 4. Architecture pattern (portable)

All implementations should follow the same lifecycle:

```
┌─────────────────────────────────────────────────────────────────┐
│  BEFORE SUITE                                                    │
│    create session → start app under coverage → baseline reset    │
│    (snapshot -r when resetCountersAfterSnapshot: true)           │
├─────────────────────────────────────────────────────────────────┤
│  FOR EACH TESTCASE (with stable testCaseId)                      │
│    tc/start (register) → run test → tc/end → snapshot -r → delta │
├─────────────────────────────────────────────────────────────────┤
│  AFTER SUITE                                                     │
│    stop app → export matrix → optional Roslyn method map         │
└─────────────────────────────────────────────────────────────────┘
```

**HTTP API contract (current — TC window):**

| Method | Path | Purpose |
|--------|------|---------|
| `POST` | `/sessions` | Create session ID + artifact folder |
| `POST` | `/sessions/{id}/start` | Build + launch app under `dotnet-coverage collect` |
| `POST` | `/coverage/tc/start` | Register testcase; optional start snapshot (legacy mode) |
| `POST` | `/coverage/tc/end` | Drain + end snapshot (`-r` if reset mode) + per-TC artifacts |
| `POST` | `/sessions/{id}/stop` | Graceful shutdown + suite export + validation |
| `GET` | `/sessions/{id}/status` | Running / phase / activeTcId |
| `GET` | `/health` | Host readiness |

**Deprecated (cumulative model):** `POST /sessions/{id}/baseline`, `POST /sessions/{id}/snapshot` — use tc/start + tc/end instead.

Bind the coverage host on a **dedicated port** (e.g. `5055`), separate from the app under test (e.g. `5045`).

---

## 5. Configuration for a new .NET application

Create or adapt a **coverage services config** (JSON). Minimal shape:

```json
{
  "coverageRoot": "coverage-sessions",
  "solutionFilter": "YourApp.slnf",
  "appHostProject": "src/YourApp.AppHost/YourApp.AppHost.csproj",
  "readinessUrl": "http://127.0.0.1:<APP_PORT>",
  "buildConfiguration": "Debug",
  "collection": {
    "provider": "dotnet-coverage",
    "fullStackOutputFile": "services/full-stack.cobertura.xml",
    "resetCountersAfterSnapshot": true
  },
  "phase2": {
    "apiBaseUrl": "http://127.0.0.1:5055",
    "failOnMissingTcEnd": true
  },
  "services": [
    {
      "name": "web",
      "projectPath": "src/Web/Web.csproj",
      "artifactProjectName": "Web",
      "required": true
    }
  ]
}
```

**Per service entry:**

| Field | Meaning |
|-------|---------|
| `name` | Stable key for output files (`services/{name}.cobertura.xml`) |
| `projectPath` | Relative path from app repo root |
| `artifactProjectName` | Assembly name used when splitting full-stack Cobertura |
| `required` | Fail validation if missing or zero hits |

Override path via repo-local `coverage.session.json` or CLI `--config`.

---

## 6. Operating procedures

### 6.1 Procedure A — Session-level coverage (smoke / manual)

**Use when:** You only need “did the running stack get exercised?”—no per-testcase split.

1. Install `dotnet-coverage` (see §3.1).
2. Build the coverage tool solution for your app.
3. From **application repo root**, run one-shot session:

   ```bash
   dotnet run --project <path-to>/CoverageSessionManager.Cli -- run --duration-seconds 45
   ```

4. Confirm output under `coverage-sessions/<SESSION_ID>/`:
   - `metadata.json` → status `Completed`
   - `services/*.cobertura.xml` → at least one line with `hits > 0` per required service
5. Optional: generate HTML per service with [ReportGenerator](https://github.com/danielpalme/ReportGenerator).

**Manual variant (longer manual test window):**

```bash
dotnet run --project <path-to>/CoverageSessionManager.Cli -- create
# note SESSION_ID from output
dotnet run --project <path-to>/CoverageSessionManager.Cli -- start --session-id <SESSION_ID>
# exercise app (browser, API, Postman)
dotnet run --project <path-to>/CoverageSessionManager.Cli -- stop --session-id <SESSION_ID>
dotnet run --project <path-to>/CoverageSessionManager.Cli -- validate --session-id <SESSION_ID>
```

**Success criteria:** Exit code `0`; each required service XML exists, parses as Cobertura, and has `hits > 0` after exercise.

---

### 6.2 Procedure B — Testcase-wise E2E coverage (primary SOP)

**Use when:** Automated suite runs many scenarios and you need **per-`testCaseId` deltas**.

#### Step 1 — Start coverage session host (Terminal 1)

```bash
cd <app-repo-root>
dotnet build <path-to>/CoverageSessionManager.slnx
dotnet run --project <path-to>/CoverageSessionManager.Host
```

Verify: `GET http://127.0.0.1:5055/health` returns healthy.

#### Step 2 — Wire test framework hooks

Implement hooks equivalent to:

| Hook | Action |
|------|--------|
| **Before suite** | `POST /sessions` → `POST .../start` (baseline `snapshot -r` if reset mode) |
| **Before scenario** | `POST /coverage/tc/start` with `testCaseId` from `@TC_*` tag |
| **After scenario** | `POST /coverage/tc/end` with status |
| **After suite** | `POST .../stop` |

**testCaseId resolution (convention):**

1. First tag matching `@TC_*` (strip `@`), or  
2. Explicit tag `testCaseId:TC_XXX`, or  
3. Fallback: sanitized scenario name (discouraged for stable matrices).

#### Step 3 — Run automated tests (Terminal 2)

Enable coverage in your test runner (Maven profile, env var, or `coverage.enabled=true`).

Example (eShop reference):

```bash
cd <test-framework-repo>
mvn clean verify -Pcoverage
```

**Do not** start AppHost separately if the coverage host already starts it (port conflict).

#### Step 4 — Validate artifacts

After suite completes, inspect:

```
coverage-sessions/<SESSION_ID>/
├── metadata.json                 # testCases[] array
├── snapshots/                    # cumulative checkpoints
├── testcases/<TC_ID>/
│   ├── metadata.json
│   └── services/*.cobertura.xml  # DELTA for this testcase only
├── services/                     # final suite-level Cobertura
└── suite-summary.json

<optional-export-root>/<SESSION_ID>/testcase-matrix.json
```

**Per-testcase validation:**

- [ ] Folder exists for each executed `@TC_*` scenario
- [ ] `testcases/<TC_ID>/metadata.json` has `status`, timestamps, scenario name
- [ ] Delta XML: lines with `hits > 0` should reflect code touched **only during that scenario** (cumulative snapshot minus previous snapshot)
- [ ] `metadata.json` at session root lists all test cases with snapshot ordinal

**Failure handling:**

| Symptom | Action |
|---------|--------|
| Session stuck `Running` | `cleanup --force`, kill orphaned `dotnet` / Docker |
| Per-TC delta = 0 (late scenarios) | Legacy diff + warmed code | Enable `resetCountersAfterSnapshot: true` |
| Suite validation failed, per-TC OK | Reset clears counters on stop | Expected; use per-TC artifacts |
| Empty delta for a scenario | No server hits or legacy warm-up | Verify UI calls backend; try reset mode |
| Port in use | Stop stray AppHost; run `cleanup --force` on coverage CLI |

---

### 6.3 Procedure C — Unit / functional tests (in-process)

**Use when:** Coverage target is code running inside `dotnet test`.

1. Add Coverlet to test or service projects (MSBuild):

   ```xml
   <!-- Directory.Build.Coverage.props (conditional import) -->
   <PackageReference Include="coverlet.msbuild" Version="6.*" />
   ```

2. Build with instrumentation:

   ```bash
   dotnet test -p:CollectCoverage=true -p:CoverletOutputFormat=cobertura
   ```

3. Collect `coverage.cobertura.xml` per test project; merge reports if needed (ReportGenerator / coverlet merge).

**Do not** mix this output with E2E testcase deltas in the same session folder without labeling—different semantics (per-test-project vs per-running-service).

---

### 6.4 Procedure D — Coverage intelligence (optional Phase 3)

**Use when:** You already have Phase 2 `testcases/TC_*/services/*.cobertura.xml` and need **method/class/module** reports.

1. Build solution (Debug).
2. Generate symbol index (Roslyn CLI or equivalent).
3. Map session folder to `coverage_intelligence_map.json` + `method-coverage-matrix.json`.

Reference commands (eShop):

```bash
dotnet run --project eShop/tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- index \
  --repo-root . --solution eShop/eShop.Web.slnf --out Data/symbol-index/symbol-index.json

dotnet run --project eShop/tools/RoslynSymbolIndex/src/RoslynSymbolIndex.Cli -- map \
  --repo-root . --symbol-index Data/symbol-index/symbol-index.json \
  --session eShop/coverage-sessions/<SESSION_ID> --compare
```

This step does **not** re-run tests.

---

## 7. How testcase deltas work (technical)

### Reset window (
esetCountersAfterSnapshot: true � recommended)

1. After app is ready, **baseline snapshot -r** clears startup-only hits.
2. 	c/start registers TC metadata only.
3. 	c/end ? drain ? **snapshot -r** ? end file is the TC window.
4. TcCoverageAttribution treats end snapshot as delta (ComputeDelta(null, end)).
5. **Splitter** writes per-service files under 	estcases/<TC_ID>/services/.

### Legacy diff (
esetCountersAfterSnapshot: false)

1. 	c/start ? start snapshot.
2. 	c/end ? end snapshot ? CoberturaHitDiff(end - start).
3. Late-suite TCs may show **zero delta** if code was warmed earlier.

Implications:

- Reset mode: each TC window is isolated; suite-level final export may show 0 hits.
- Legacy mode: order matters; shared warm-up bleeds into zero deltas for late TCs.
- Restarting the app mid-suite requires a new session.

---

## 8. Adapting this SOP to your application

| Step | Task |
|------|------|
| 1 | Read [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md) |
| 2 | Copy `tools/CoverageSessionManager/` (and optionally `tools/RoslynSymbolIndex/`) |
| 3 | Replace `coverage-services.json` with your web project, ports, and service list |
| 4 | Set `resetCountersAfterSnapshot: true` unless you need legacy diff |
| 5 | Wire tc/start + tc/end hooks in your test framework |
| 6 | Tag scenarios with stable `@TC_*` IDs |
| 7 | Run once; validate `testcases/TC_*/services/*.xml` |
| 8 | Optional: Roslyn index + `coverage-intelligence.ps1` |

**Non-Aspire apps:** Replace AppHost launch with `dotnet run --project <YourWeb.csproj>` wrapped in `dotnet-coverage collect`; keep snapshot/diff pipeline identical.

**Playwright-only repos:** Use a fixture: `beforeAll` → start session API; `afterEach` → snapshot when `test.info().title` maps to `TC_ID`; `afterAll` → stop.

---

## 9. CI/CD integration guidelines

| Practice | Recommendation |
|----------|----------------|
| Session isolation | One `SESSION_ID` per pipeline job |
| Artifact publish | Upload `coverage-sessions/<SESSION_ID>/` as build artifact |
| Gate | Fail job if `validate` fails or required service has zero hits |
| Duration | E2E + coverage is slower; allocate startup timeout ≥ 300s for large stacks |
| Parallelism | Do not run two coverage sessions on same agent |
| Secrets | No credentials in `metadata.json` or Cobertura XML |

---

## 10. Troubleshooting quick reference

| Issue | Likely cause | Fix |
|-------|----------------|-----|
| All deltas empty | Tests mocked or UI-only; no backend calls | Assert network calls; disable over-mocking |
| `5045` / app port in use | Duplicate AppHost | Use only coverage host start; cleanup |
| `5055` unreachable | Host not running | Start `CoverageSessionManager.Host` first |
| Validation: zero hits | Insufficient exercise or wrong readiness URL | Extend run duration; hit APIs manually once |
| dotnet-coverage not found | Tool not installed | `dotnet tool install dotnet-coverage --global` |
| Docker errors | Engine not running | Start Docker; WSL: `docker info` |
| Huge full-stack, empty split | Wrong `artifactProjectName` | Match assembly name in Cobertura packages |

Emergency cleanup (eShop CLI):

```bash
dotnet run --project tools/CoverageSessionManager/src/CoverageSessionManager.Cli -- cleanup --force
```

---

## 11. Roles and responsibilities

| Role | Responsibility |
|------|----------------|
| **Dev** | Maintain `coverage-services.json`, PDBs, AppHost health |
| **Automation** | Stable `@TC_*` tags, hook implementation, `-Pcoverage` profile |
| **QA lead** | Define minimum hit thresholds per module |
| **Platform** | Install dotnet-coverage on agents, artifact retention |

---

## 12. Related documentation (this repository)

| Document | Location |
|----------|----------|
| **Portable implementation plan** | `.cursor/plans/dotnet_testcase_coverage_portable_implementation.plan.md` |
| Coverage run guide | `Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md` |
| nopCommerce master plan | `.cursor/plans/nopcommerce_dotnet_coverage_tc_window.plan.md` |
| Phase 2 TC window | `.cursor/plans/nopcommerce_phase_2_testcase_coverage.plan.md` |
| Phase 3 Roslyn plan | `.cursor/plans/nopcommerce_phase_3_roslyn_mapping.plan.md` |
| Run script | `ui-automation/run-admin-coverage.ps1` |

---

## 13. Document control

| Version | Date | Summary |
|---------|------|---------|
| 1.0 | 2026-06-04 | Initial SOP: cumulative snapshot model |
| 2.0 | 2026-06-15 | TC window API; reset-window attribution; nopCommerce reference |

**Review cadence:** Update when adding a new service, changing AppHost ports, or switching collection provider (`dotnet-coverage` vs `coverlet`).
