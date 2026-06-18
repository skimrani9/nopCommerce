# Coverage implementation plans

Use these plans to implement or port the **testcase-wise E2E coverage pipeline** (.NET + dotnet-coverage + UI hooks + Roslyn mapping).

## Start here

| Goal | Document |
|------|----------|
| **Implement on a new project** | [dotnet_testcase_coverage_portable_implementation.plan.md](dotnet_testcase_coverage_portable_implementation.plan.md) |
| **General SOP / troubleshooting** | [DOTNET_TESTCASE_COVERAGE_SOP.md](DOTNET_TESTCASE_COVERAGE_SOP.md) |
| **Run nopCommerce today** | [Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md](../Docs/COVERAGE-MAPPING-SETUP-AND-RUN.md) |

## nopCommerce plans (reference implementation)

| Phase | Plan | Status |
|-------|------|--------|
| Master (TC window + hooks) | [nopcommerce_dotnet_coverage_tc_window.plan.md](nopcommerce_dotnet_coverage_tc_window.plan.md) | Implemented |
| Phase 1 — Session manager | [nopcommerce_coverage.plan.md](nopcommerce_coverage.plan.md) | Implemented |
| Phase 2 — TC window API | [nopcommerce_phase_2_testcase_coverage.plan.md](nopcommerce_phase_2_testcase_coverage.plan.md) | Implemented + reset mode |
| Phase 3 — Roslyn mapping | [nopcommerce_phase_3_roslyn_mapping.plan.md](nopcommerce_phase_3_roslyn_mapping.plan.md) | Implemented |

## Current attribution model

**Reset window** (`collection.resetCountersAfterSnapshot: true`):

- Session ready → `snapshot --reset` (clear startup)
- `tc/start` → register only (no snapshot)
- `tc/end` → `snapshot --reset` → per-TC Cobertura XML

Replaces legacy **start/end diff** that caused zero-delta on late suite scenarios.

Validated session: `20260615-161638-d9a983c8`.
