# Coverage Session Manager — nopCommerce

## Prerequisites

- .NET SDK **10.0** for `Nop.Web` and Coverage Session Manager (see repo `global.json`)
- `dotnet tool install dotnet-coverage --global`
- Installed nopCommerce at `http://localhost`
- Java 21 + Maven for `ui-automation` (Phase 2 E2E only)

### WSL / Docker nopCommerce

If nopCommerce runs in **Docker on WSL** (container bound to port 80), Coverage Session Manager cannot attach to that process. CSM **starts its own** `Nop.Web` under `dotnet-coverage collect`.

Before `start` or `-Pcoverage` E2E:

1. Stop the web container: `wsl docker stop nopcommerce`
2. Ensure port 80 is free on Windows (`wslrelay` should not listen on `:80`)
3. Windows `Nop.Web` must reach your database (e.g. publish Postgres to `localhost:5432` or point `App_Data` settings at a reachable host)
4. Run CSM CLI or Host — it builds, collects, and serves on `http://localhost`
5. After the run: `wsl docker start nopcommerce` to restore your Docker stack

`dotnet-coverage` instruments only the process it launches, not an already-running Docker container.

---

## Phase 1 — Session-level coverage (CLI)

Use when you need suite-level Cobertura after exercising Nop.Web (no per-testcase deltas).

### One-shot smoke

```powershell
tools\CoverageSessionManager\scripts\nopcommerce-coverage-smoke.ps1 -DurationSeconds 45
```

Or via CLI:

```powershell
cd tools\CoverageSessionManager
dotnet run --project src\CoverageSessionManager.Cli -- run --duration-seconds 45
```

Exercise `http://localhost/admin` during the wait window for non-zero hits.

### Manual lifecycle

```powershell
dotnet run --project src\CoverageSessionManager.Cli -- create
dotnet run --project src\CoverageSessionManager.Cli -- start --session-id <SESSION_ID>
# exercise app
dotnet run --project src\CoverageSessionManager.Cli -- stop --session-id <SESSION_ID>
dotnet run --project src\CoverageSessionManager.Cli -- validate --session-id <SESSION_ID>
```

### CLI commands

| Command | Description |
|---------|-------------|
| `create [--label <text>]` | Create session folder + acquire lock |
| `start --session-id <id>` | Build solution, launch Nop.Web under collect |
| `stop --session-id <id>` | Graceful shutdown, split artifacts, validate |
| `status --session-id <id>` | Session status |
| `validate --session-id <id>` | Required services must exist with `hits > 0` |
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
│   └── nop-web-framework.cobertura.xml
├── logs/
│   ├── session.log
│   └── nop-web.stderr.log
└── runtime/
    └── processes.json
```

**Success:** exit code `0`; `nop-web`, `nop-services`, and `nop-web-framework` Cobertura files exist with `hits > 0`.

---

## Phase 2 — Testcase-wise coverage (E2E)

### Critical rules (TC window)

1. `@Before` → `POST /coverage/tc/start` → CLR baseline snapshot
2. `@After` → `POST /coverage/tc/end` → drain → end snapshot → delta = end − start
3. Inter-TC gap hits are subtracted at the next `tc/start`, never attributed to the next TC
4. Do **not** start Nop.Web manually when running `-Pcoverage`

### Run coverage E2E

```powershell
# Terminal 1
cd tools\CoverageSessionManager
dotnet run --project src\CoverageSessionManager.Host\CoverageSessionManager.Host.csproj

# Terminal 2
cd ui-automation
mvn clean test -Pcoverage "-Dcucumber.filter.tags=@Administrator and not @wip"
```

Or:

```powershell
tools\CoverageSessionManager\scripts\nopcommerce-coverage-e2e.ps1 -Coverage
```

### Phase 2 artifacts (additional paths)

```
coverage-sessions/{SESSION_ID}/
├── snapshots/
│   ├── 001-TC-NC-T31001-start-full.cobertura.xml
│   └── 001-TC-NC-T31001-end-full.cobertura.xml
├── testcases/TC-NC-T*/metadata.json + services/*.cobertura.xml
├── suite-summary.json
├── logs/snapshot-latency.jsonl

Data/coverage-runs/{SESSION_ID}/testcase-matrix.json
```

### Phase 2 validation

- `POST /coverage/tc/start` returns **202 Accepted** with `domainFilter` and `snapshotOrdinal`
- `coverage.failOnMissingTcEnd=true` (Maven `-Pcoverage`) fails the suite if any TC missing `tc/end`
- Every `@TC-NC-T*` scenario should produce `testcases/{id}/` with domain-filtered delta Cobertura

---

## P0 spike (manual validation)

```powershell
tools\CoverageSessionManager\scripts\p0-spike.ps1
```

Records snapshot latency samples and writes `snapshot-latency.json` with P50/P95.

## Session start behavior

`start` builds `src/NopCommerce.sln` with `-p:CollectCoverage=true` (full PDBs), then launches Nop.Web under `dotnet-coverage collect` with `--no-build`.

## HTTP API (Host :5055)

| Method | Path |
|--------|------|
| POST | `/sessions` |
| POST | `/sessions/{id}/start` |
| POST | `/sessions/{id}/stop` |
| POST | `/coverage/tc/start` |
| POST | `/coverage/tc/end` |
| GET | `/health` |

---

## Phase 3 — Roslyn intelligence

After a Phase 2 session with `testcases/TC-NC-T*/` folders:

```powershell
tools\RoslynSymbolIndex\scripts\coverage-intelligence.ps1 -SessionId {SESSION_ID}
```

See `tools/RoslynSymbolIndex/USER_GUIDE.md` for index + map details.
