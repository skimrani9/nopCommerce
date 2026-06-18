---
name: nopCommerce Coverage P1
overview: "Phase 1: Coverage Session Manager for the nopCommerce monolith (Nop.Web + dotnet-coverage). Implemented — see portable plan for new projects."
todos:
  - id: m0-spike
    content: "Spike dotnet-coverage collect wrapping dotnet run Nop.Web; confirm Cobertura hits after /admin login"
    status: completed
  - id: p1-scaffold
    content: "Scaffold tools/CoverageSessionManager + coverage-services.json for NopCommerce.sln / Nop.Web"
    status: completed
  - id: p1-orchestrator
    content: "SessionOrchestrator + ProcessManager + CLI create/start/stop/status/validate/cleanup"
    status: completed
  - id: p1-splitter
    content: "CoberturaPackageSplitter for nop-web, nop-services, nop-web-framework, nop-data, nop-core"
    status: completed
  - id: p1-host-stub
    content: "CoverageSessionManager.Host on 5055 + Phase 2/3 endpoints"
    status: completed
  - id: p1-docs
    content: "Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md + portable implementation plan"
    status: completed
isProject: false
---

# Phase 1: Coverage Session Manager — nopCommerce

> **New project:** [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md)

**Next phases:**

| Phase | Plan | Scope |
|-------|------|-------|
| **Master plan** | [nopcommerce_dotnet_coverage_tc_window.plan.md](nopcommerce_dotnet_coverage_tc_window.plan.md) | **Full implementation** — complete |
| **Portable** | [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md) | **Port to new projects** |
| **2** | [nopcommerce_phase_2_testcase_coverage.plan.md](nopcommerce_phase_2_testcase_coverage.plan.md) | Detailed TC-window API spec (see master plan) |
| **3** | [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md) | Roslyn method-level map (after master plan complete) |

**SOP:** [DOTNET_TESTCASE_COVERAGE_SOP.md](DOTNET_TESTCASE_COVERAGE_SOP.md)

**eShop reference (port C#, not config):** [coverage_session_manager_p1_f1785b9d.plan.md](coverage_session_manager_p1_f1785b9d.plan.md)

---

## Executive summary

**Feasibility: High.** nopCommerce is a single ASP.NET Core MVC host ([Nop.Web](src/Presentation/Nop.Web/Nop.Web.csproj)) on .NET 10 with clear layer boundaries (Core, Data, Services, Web.Framework, Web). Existing [ui-automation](ui-automation/) admin suite (60 scenarios) exercises admin + selective storefront paths via helpers like `CheckoutOrderHelper`.

**Phase 1 delivers:** `tools/CoverageSessionManager/` that (1) builds with PDBs, (2) launches **Nop.Web only** under `dotnet-coverage collect`, (3) enforces **one session at a time**, (4) collects **per-assembly Cobertura XML**, (5) persists artifacts under `coverage-sessions/{SESSION_ID}/`, and (6) validates via CLI.

**Out of scope for Phase 1:** testcase snapshot/diff (Phase 2), Roslyn mapping (Phase 3), plugin coverage, CI gates.

**Primary technical bet:** `dotnet-coverage collect` wrapping `dotnet run --project Nop.Web` with graceful shutdown as flush trigger — simpler than eShop Aspire multi-process.

---

## Architecture

```mermaid
flowchart TB
    subgraph clients [Phase 2 Client]
        JavaHooks[ui-automation CoverageSessionHooks]
        CliUser[CLI operator]
    end

    subgraph csm [Coverage Session Manager]
        Host[Host :5055]
        Orchestrator[SessionOrchestrator]
        ProcessMgr[ProcessManager]
        Splitter[CoberturaPackageSplitter]
        Validator[CoverageValidator]
    end

    subgraph runtime [nopCommerce Runtime]
        Web[Nop.Web Kestrel]
        Svc[Nop.Services in-process]
        Data[Nop.Data in-process]
    end

    subgraph artifacts [Artifact Store]
        SessionDir["coverage-sessions/SESSION_ID/"]
    end

    CliUser --> Orchestrator
    JavaHooks -.-> Host
    Host --> Orchestrator
    Orchestrator --> ProcessMgr
    ProcessMgr --> Web
    Web --> Svc
    Web --> Data
    Orchestrator --> Splitter
    Splitter --> SessionDir
    Validator --> SessionDir
```

---

## nopCommerce vs eShop P1

| Aspect | eShop P1 | nopCommerce P1 |
|--------|----------|----------------|
| Orchestration | Aspire AppHost → 7 child services | `dotnet run Nop.Web` only |
| Collector | Coverlet per service + env bridge | **dotnet-coverage** on single process |
| AppHost bridge | `ApplyCoverageSessionEnv` | **Not needed** |
| Readiness | `:5045` | `http://localhost` |
| Service artifacts | 7 API/worker XML files | Split one full-stack XML by assembly name |
| Message drain | RabbitMQ workers | Optional delay for scheduled tasks |

---

## Tool layout

```
tools/CoverageSessionManager/
├── CoverageSessionManager.slnx
├── config/coverage-services.json
├── src/
│   ├── CoverageSessionManager.Contracts/     # ICoverageSessionClient (stable for Phase 2)
│   ├── CoverageSessionManager.Core/
│   ├── CoverageSessionManager.Infrastructure/
│   ├── CoverageSessionManager.Cli/
│   └── CoverageSessionManager.Host/          # Phase 1: create/start/stop/status; Phase 2 adds snapshot
├── scripts/
│   └── nopcommerce-coverage-smoke.ps1
└── USER_GUIDE.md
```

Add to repo `.gitignore`: `coverage-sessions/`

---

## coverage-services.json

```json
{
  "coverageRoot": "coverage-sessions",
  "solutionFilter": "src/NopCommerce.sln",
  "webProject": "src/Presentation/Nop.Web/Nop.Web.csproj",
  "readinessUrl": "http://localhost",
  "buildConfiguration": "Debug",
  "collection": {
    "provider": "dotnet-coverage",
    "fullStackOutputFile": "services/full-stack.cobertura.xml"
  },
  "phase2": {
    "apiBaseUrl": "http://127.0.0.1:5055"
  },
  "services": [
    { "name": "nop-web", "projectPath": "src/Presentation/Nop.Web/Nop.Web.csproj", "artifactProjectName": "Nop.Web", "required": true },
    { "name": "nop-web-framework", "projectPath": "src/Presentation/Nop.Web.Framework/Nop.Web.Framework.csproj", "artifactProjectName": "Nop.Web.Framework", "required": true },
    { "name": "nop-services", "projectPath": "src/Libraries/Nop.Services/Nop.Services.csproj", "artifactProjectName": "Nop.Services", "required": true },
    { "name": "nop-data", "projectPath": "src/Libraries/Nop.Data/Nop.Data.csproj", "artifactProjectName": "Nop.Data", "required": false },
    { "name": "nop-core", "projectPath": "src/Libraries/Nop.Core/Nop.Core.csproj", "artifactProjectName": "Nop.Core", "required": false }
  ]
}
```

---

## Session lifecycle

```mermaid
stateDiagram-v2
    [*] --> Created: CreateSession
    Created --> Building: dotnet_build
    Building --> Starting: LaunchNopWebUnderCollect
    Starting --> Running: readinessUrl_200
    Running --> Stopping: StopSession
    Stopping --> Collecting: ProcessExited
    Collecting --> Completed: ArtifactsValid
    Collecting --> Failed: MissingArtifacts
    Failed --> [*]
    Completed --> [*]
```

**Launch:**

```bash
dotnet-coverage collect --session-id {SESSION_ID} --output {fullStackPath} \
  dotnet run --project src/Presentation/Nop.Web/Nop.Web.csproj --no-build
```

**Graceful shutdown:** Ctrl+C to Nop.Web → Coverlet/dotnet-coverage flush → split artifacts → release lock.

**Single-session lock:** `coverage-sessions/.active-session.lock`

---

## ICoverageSessionClient (design for Phase 2)

```csharp
public interface ICoverageSessionClient
{
    Task<CoverageSessionDescriptor> CreateAsync(CoverageSessionOptions? options = null, CancellationToken ct = default);
    Task StartAsync(string sessionId, CancellationToken ct = default);
    Task StopAsync(string sessionId, CancellationToken ct = default);
    Task<CoverageSessionStatus> GetStatusAsync(string sessionId, CancellationToken ct = default);
    // Phase 2 adds: TcStartAsync, TcEndAsync via POST /coverage/tc/start + /coverage/tc/end
}
```

Phase 1 CLI implements create/start/stop/status/validate. Phase 1 Host exposes suite lifecycle; Phase 2 adds `CoverageController` for per-TC CLR window snapshots (see [Phase 2 plan](nopcommerce_phase_2_testcase_coverage.plan.md)).

---

## Artifact layout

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

---

## Milestones

| ID | Task | Validation |
|----|------|------------|
| **M0** | dotnet-coverage spike on Nop.Web | Manual `/admin` login → full-stack XML with hits |
| **M1** | Scaffold solution + config + `.gitignore` | `dotnet build tools/CoverageSessionManager` |
| **M2** | ProcessManager + Orchestrator + CLI | Smoke: create → start → stop → validate |
| **M3** | CoberturaPackageSplitter + Validator | Required services have `hits > 0` |
| **M4** | Host on 5055 (create/start/stop/status) | `curl` lifecycle without CLI |
| **M5** | USER_GUIDE + smoke script | 5 consecutive runs ≥90% graceful shutdown |

**Phase 1 exit criteria:**

- [ ] One active session enforced
- [ ] `nop-web` + `nop-services` + `nop-web-framework` produce valid Cobertura after admin smoke
- [ ] No orphan `dotnet` after stop
- [ ] Contracts assembly ready for [Phase 2](nopcommerce_phase_2_testcase_coverage.plan.md)

---

## Risks

| Risk | Mitigation |
|------|------------|
| Port 80 conflict | Configurable `readinessUrl`; document IIS stop |
| dotnet-coverage not installed | Document `dotnet tool install dotnet-coverage --global` |
| DB not installed | Prerequisite: nopCommerce install wizard complete |
| Forced kill loses coverage | Graceful shutdown sequence; Windows Job Object for tree |
| Large monolith XML | Acceptable for P1; Phase 2 deltas are smaller |

---

## Document control

| Version | Summary |
|---------|---------|
| 1.0 | Phase 1 only; Phase 2/3 in dedicated nopCommerce plans |
