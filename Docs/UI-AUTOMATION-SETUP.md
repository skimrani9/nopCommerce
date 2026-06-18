# UI Automation — Setup and Run Guide

**Project:** `ui-automation/`  
**Stack:** Java 21 · Maven · Selenium 4 · Cucumber 7 · TestNG · Page Object Model  
**Related docs:** [.NET Project Setup](./DOTNET-PROJECT-SETUP-AND-FEATURES.md) · [Coverage Mapping](./COVERAGE-MAPPING-SETUP-AND-RUN.md) · [E2E Scenarios](./E2E-SCENARIOS.md)

---

## 1. Overview

The `ui-automation` project provides **admin-area end-to-end tests** for nopCommerce. Tests are written in Gherkin (Cucumber feature files) and executed against a running store via Selenium WebDriver.

| Mode | Base URL | Maven profile |
|------|----------|---------------|
| Standard (Docker store) | `http://localhost` | `admin-all` |
| Coverage (CSM-managed Nop.Web) | `http://localhost:5000` | `admin-all-coverage` |

---

## 2. Prerequisites

| Requirement | Version |
|-------------|---------|
| Java JDK | **21** |
| Apache Maven | 3.9+ |
| Google Chrome | Latest (WebDriverManager auto-downloads driver) |
| Python 3 | For CAPTCHA disable script (optional but recommended) |
| WSL + Docker | For Postgres CAPTCHA/DB helper scripts on Windows |
| Running nopCommerce | Docker on `:80` or CSM on `:5000` for coverage |

Verify:

```powershell
java -version    # openjdk 21
mvn -version
```

---

## 3. Project structure

```
ui-automation/
├── pom.xml                          # Maven build, profiles, dependencies
├── run-admin-tests.ps1              # Quick test runner (with optional -Coverage)
├── run-admin-coverage.ps1             # Full coverage pipeline (CSM + tests + Phase 3)
├── scripts/
│   ├── disable_captcha_wsl.py       # Disables reCAPTCHA via Postgres
│   └── disable_captcha.py
└── src/test/
    ├── java/com/nopcommerce/automation/
    │   ├── config/                  # ConfigReader, DriverManager
    │   ├── coverage/                # CoverageSessionHooks, CoverageSessionClient
    │   ├── pages/                   # Page Object Model (admin + storefront)
    │   ├── runners/                 # AdminTestRunner (Cucumber + TestNG)
    │   ├── steps/                   # Step definitions
    │   └── utils/                   # AdminEnvironmentHelper, helpers
    └── resources/
        ├── config/
        │   ├── local.properties.example
        │   └── qa.properties
        └── features/admin/          # 11 admin feature files
```

---

## 4. Configuration

### 4.1 Local properties

Copy the example file and set credentials:

```powershell
cd ui-automation\src\test\resources\config
copy local.properties.example local.properties
```

Edit `local.properties`:

```properties
base.url=http://localhost
browser=chrome
explicit.wait.seconds=20

admin.email=admin@yourstore.com
admin.password=YOUR_ADMIN_PASSWORD
customer.email=john.doe@example.com
customer.password=YOUR_CUSTOMER_PASSWORD
```

**Priority order** for any setting: environment variable → JVM system property → properties file.

| Property key | Environment variable |
|--------------|---------------------|
| `admin.email` | `ADMIN_EMAIL` |
| `admin.password` | `ADMIN_PASSWORD` |
| `customer.email` | `CUSTOMER_EMAIL` |
| `customer.password` | `CUSTOMER_PASSWORD` |
| `base.url` | `-Dbase.url=...` (Maven) |

### 4.2 Store prerequisites

Before admin tests:

1. nopCommerce must be **installed** with an admin user matching `admin.email` / `admin.password`.
2. **CAPTCHA** on the login page is auto-disabled by `AdminEnvironmentHelper` via `scripts/disable_captcha_wsl.py` (requires WSL + Postgres container `nopcommerce_postgres_server`).
3. For customer scenarios, a registered customer account must exist or be created by test steps.

---

## 5. Implemented admin features

Admin scenarios live under `src/test/resources/features/admin/`:

| Feature file | Module | Test case prefix |
|--------------|--------|------------------|
| `admin_login_security.feature` | Admin Login & Security | `TC-NC-T29xxx` |
| `admin_dashboard.feature` | Admin Dashboard | `TC-NC-T30xxx` |
| `admin_product_management.feature` | Product Management | `TC-NC-T31xxx` |
| `admin_category_management.feature` | Category Management | `TC-NC-T32xxx` |
| `admin_order_management.feature` | Order Management | `TC-NC-T34xxx` |
| `admin_shipment_management.feature` | Shipment Management | `TC-NC-T35xxx` |
| `admin_customer_management.feature` | Customer Management | `TC-NC-T36xxx` |
| `admin_discount_management.feature` | Discount Management | `TC-NC-T37xxx` |
| `admin_tax_configuration.feature` | Tax Configuration | `TC-NC-T38xxx` |
| `admin_shipping_configuration.feature` | Shipping Configuration | `TC-NC-T39xxx` |
| `admin_payment_configuration.feature` | Payment Configuration | `TC-NC-T40xxx` |

Each scenario is tagged with `@TC-NC-Txxxxx` for coverage correlation. Additional tags include `@admin`, `@smoke`, `@regression`, `@wip` (work in progress — excluded by default).

---

## 6. Running tests (standard mode)

### 6.1 PowerShell helper (recommended)

```powershell
cd ui-automation
.\run-admin-tests.ps1
```

Options:

```powershell
.\run-admin-tests.ps1 -Tags "@admin and not @wip"
.\run-admin-tests.ps1 -Tags "@TC-NC-T29001"
.\run-admin-tests.ps1 -BaseUrl "http://localhost" -FailOnTestFailure
```

### 6.2 Maven directly

```powershell
cd ui-automation
mvn test -Padmin-all "-Dcucumber.filter.tags=@admin and not @wip"
```

Run a single testcase:

```powershell
mvn test -Padmin-all "-Dcucumber.filter.tags=@TC-NC-T29001"
```

### 6.3 Maven profiles

| Profile | Description |
|---------|-------------|
| `admin-all` | All `@admin` scenarios (excludes `@wip`); continues on failure |
| `coverage` | Enables coverage hooks only |
| `admin-all-coverage` | Admin tests + coverage hooks; base URL `localhost:5000` |

---

## 7. Running tests with coverage

Coverage mode requires the **Coverage Session Manager Host** to own the Nop.Web process. Do not start Nop.Web manually.

### 7.1 One-command pipeline (recommended)

```powershell
cd ui-automation
.\run-admin-coverage.ps1
```

This script:

1. Ensures Postgres on `localhost:5433`
2. Syncs Windows `appsettings.json` from Docker
3. Stops Docker `nopcommerce` container
4. Starts CSM Host on `http://127.0.0.1:5055`
5. Launches Nop.Web under `dotnet-coverage` on `http://localhost:5000`
6. Runs Maven with `-Padmin-all-coverage`
7. Stops session and optionally runs Phase 3 Roslyn mapping
8. Restarts Docker `nopcommerce`

### 7.2 Options

```powershell
.\run-admin-coverage.ps1 -TestCaseLimit 10          # First N unique TC tags
.\run-admin-coverage.ps1 -AllTests                  # All @admin scenarios
.\run-admin-coverage.ps1 -Tags "@TC-NC-T32001 or @TC-NC-T32002"
.\run-admin-coverage.ps1 -SkipPhase3                # Skip Roslyn mapping
.\run-admin-coverage.ps1 -FailOnTestFailure         # Fail build on test errors
.\run-admin-coverage.ps1 -CleanMaven                # mvn clean test
```

### 7.3 Manual two-terminal mode

**Terminal 1 — CSM Host:**

```powershell
cd tools\CoverageSessionManager
dotnet run --project src\CoverageSessionManager.Host\CoverageSessionManager.Host.csproj
```

**Terminal 2 — Tests:**

```powershell
cd ui-automation
.\run-admin-tests.ps1 -Coverage
```

---

## 8. Test reports

After a run, reports are generated under `ui-automation/target/`:

| Output | Path |
|--------|------|
| Cucumber HTML | `target/cucumber-reports/cucumber.html` |
| Cucumber JSON | `target/cucumber-reports/cucumber.json` |
| Extent report | Configured via `extent.properties` |
| Coverage run log | `admin-coverage-run.log` (when using `run-admin-coverage.ps1`) |

---

## 9. Framework design

### Page Object Model

- **Pages** (`pages/admin/`, `pages/storefront/`, `pages/customer/`) encapsulate locators and UI actions.
- **Steps** (`steps/`) bind Gherkin steps to page methods.
- **Hooks** (`steps/Hooks.java`) manage WebDriver lifecycle per scenario.

### Coverage integration

When `coverage.enabled=true` (Maven `-Pcoverage` or `-Padmin-all-coverage`):

- `@BeforeAll` — resolve or create coverage session
- `@Before` — `POST /coverage/tc/start` for scenarios tagged `@TC-NC-T*`
- `@After` — `POST /coverage/tc/end` to capture per-testcase Cobertura delta
- `@AfterAll` — stop session (unless externally managed)

See [COVERAGE-MAPPING-SETUP-AND-RUN.md](./COVERAGE-MAPPING-SETUP-AND-RUN.md) for artifact locations.

---

## 10. Troubleshooting

| Issue | Resolution |
|-------|------------|
| `Configuration file not found: config/local.properties` | Copy `local.properties.example` to `local.properties` |
| Admin login fails | Verify credentials; run CAPTCHA disable script; check `base.url` |
| `CSM Host not running` | Start host or use `run-admin-coverage.ps1` |
| Tests hit wrong port | Standard: `:80`; Coverage: `:5000` — check `-Dbase.url` |
| Chrome/driver issues | Update Chrome; WebDriverManager fetches matching driver |
| `@wip` scenarios run unexpectedly | Default filter is `@admin and not @wip` |
| Stale impersonation errors | `AdminEnvironmentHelper` clears DB state via WSL Postgres |

---

## 11. Adding new scenarios

1. Add scenarios to the appropriate `features/admin/*.feature` file.
2. Tag each scenario with a unique `@TC-NC-Txxxxx` ID (required for coverage).
3. Implement step definitions in `steps/` if new steps are needed.
4. Add page objects in `pages/admin/` for new UI interactions.
5. Register the module prefix in `tools/CoverageSessionManager/config/coverage-services.json` under `domainFilters` if it is a new module range.

Refer to [E2E-SCENARIOS.md](./E2E-SCENARIOS.md) for the master scenario catalog.
