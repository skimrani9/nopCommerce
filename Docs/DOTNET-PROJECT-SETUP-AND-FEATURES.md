# nopCommerce .NET Project — Setup and Features

**Version:** 1.0  
**Solution:** `src/NopCommerce.sln`  
**Target framework:** .NET 10.0 (`net10.0`)  
**Related docs:** [UI Automation Setup](./UI-AUTOMATION-SETUP.md) · [Coverage Mapping](./COVERAGE-MAPPING-SETUP-AND-RUN.md) · [E2E Scenarios](./E2E-SCENARIOS.md) · [System Personas](./SYSTEM-PERSONAS-AND-ROLES.md)

---

## 1. Overview

This repository contains the **nopCommerce** open-source e-commerce platform (version 5.00) plus supporting tooling for UI automation and code-coverage intelligence. The application is an ASP.NET Core MVC solution with a public storefront and an admin area.

| Area | URL (typical) |
|------|----------------|
| Storefront | `http://localhost` or `http://localhost:5000` |
| Admin panel | `/admin` |

---

## 2. Solution architecture

```
src/
├── Libraries/
│   ├── Nop.Core/          # Domain entities, caching, configuration
│   ├── Nop.Data/          # EF Core data access, migrations
│   └── Nop.Services/      # Business logic services
├── Presentation/
│   ├── Nop.Web/           # MVC app (storefront + admin UI)
│   └── Nop.Web.Framework/ # Shared web infrastructure
├── Plugins/               # Optional feature plugins (payments, shipping, tax, etc.)
└── Tests/
    └── Nop.Tests/         # Unit and integration tests

tools/
├── CoverageSessionManager/   # Runtime coverage collection (Phases 1–2)
└── RoslynSymbolIndex/        # Symbol index + method mapping (Phase 3)
```

### Layer responsibilities

| Project | Role |
|---------|------|
| **Nop.Core** | Domain model, enums, settings, caching abstractions |
| **Nop.Data** | Database providers (SQL Server, PostgreSQL, MySQL), repositories, migrations |
| **Nop.Services** | Catalog, orders, customers, payments, shipping, tax, ACL, and all business services |
| **Nop.Web.Framework** | MVC filters, validators, routing, admin/public infrastructure |
| **Nop.Web** | Controllers, views, static assets, `App_Data` configuration |
| **Plugins** | Pluggable extensions loaded at runtime |

---

## 3. Prerequisites

| Requirement | Version / notes |
|-------------|-----------------|
| .NET SDK | **10.0.100** (pinned in `global.json`) |
| Database | SQL Server, PostgreSQL, or MySQL |
| IDE (optional) | Visual Studio 2022+ or VS Code with C# Dev Kit |
| Docker (optional) | For containerized nopCommerce (`docker-compose.yml`) |
| WSL (optional) | Used in this repo for Docker-based Postgres coverage workflows |

Install the SDK:

```powershell
dotnet --version   # Should report 10.0.x
```

---

## 4. Local setup

### 4.1 Clone and restore

```powershell
cd c:\Users\Imran.Shaikh\Studio\DotNet_Repo\nopCommerce
dotnet restore src\NopCommerce.sln
```

### 4.2 Build

```powershell
dotnet build src\NopCommerce.sln -c Debug
```

For coverage runs, the Coverage Session Manager builds with `-p:CollectCoverage=true` to emit full PDBs.

### 4.3 Run Nop.Web (development)

```powershell
dotnet run --project src\Presentation\Nop.Web\Nop.Web.csproj
```

By default Kestrel listens on `http://localhost:5000` and `https://localhost:5001` unless configured otherwise in `App_Data/appsettings.json`.

### 4.4 First-time installation

1. Start Nop.Web and open the install wizard in a browser.
2. Choose database provider and connection string.
3. Create the administrator account.
4. Complete sample data installation if desired.

Configuration is stored under `src/Presentation/Nop.Web/App_Data/` (`appsettings.json`, `dataSettings.json`, plugins configuration).

### 4.5 Docker setup (optional)

The repo includes `docker-compose.yml` with:

- **nopcommerce** web container on port **80**
- **nopcommerce_mssql_server** (SQL Server 2019 Express)

```powershell
docker compose up -d
```

Access the store at `http://localhost`. This stack uses MSSQL by default.

> **Note:** Many automation and coverage workflows in this repo use **PostgreSQL in Docker (WSL)** on port **5433** with a Windows-hosted `Nop.Web` on port **5000**. See [Coverage Mapping Setup](./COVERAGE-MAPPING-SETUP-AND-RUN.md) for that path.

---

## 5. Database options

nopCommerce supports:

- **Microsoft SQL Server** (default in `docker-compose.yml`)
- **PostgreSQL**
- **MySQL**

Connection strings are configured during install or in `App_Data/dataSettings.json`. For coverage automation, Postgres is published to `localhost:5433` via `tools/CoverageSessionManager/scripts/ensure-postgres-for-coverage.ps1`.

---

## 6. Key application features

nopCommerce is a full-featured e-commerce platform. The table below summarizes major capability areas relevant to this repo's automation and coverage work.

### 6.1 Storefront (public)

| Module | Highlights |
|--------|------------|
| Catalog | Categories, manufacturers, search, filtering, sorting |
| Product detail | Attributes, variants, reviews, related products |
| Cart & checkout | Guest and registered checkout, multiple payment methods |
| Customer account | Registration, login, addresses, order history, wishlist |
| Content | Blog, CMS topics, newsletter, contact us |

### 6.2 Admin area

| Module | Highlights |
|--------|------------|
| Login & security | Admin authentication, MFA, ACL permissions |
| Dashboard | Sales statistics, activity widgets |
| Catalog admin | Products, categories, attributes, manufacturers |
| Sales | Orders, shipments, returns, gift cards |
| Customers | CRUD, roles, impersonation |
| Promotions | Discounts, coupons, reward points |
| Configuration | Tax, shipping, payment methods, stores, languages |
| System | Plugins, scheduled tasks, import/export, reports |

### 6.3 Technical features

- Async throughout the service layer
- Plugin architecture with dynamic loading
- Multi-store and multi-language support
- ACL-based permissions (role → permission mapping)
- Multi-factor authentication (e.g. Google Authenticator plugin)
- Web farm support and distributed caching options
- REST Web API via optional plugin

For the full E2E scenario registry (50 modules, 247 scenarios), see [E2E-SCENARIOS.md](./E2E-SCENARIOS.md). For personas and roles, see [SYSTEM-PERSONAS-AND-ROLES.md](./SYSTEM-PERSONAS-AND-ROLES.md).

---

## 7. Running unit tests

```powershell
dotnet test src\Tests\Nop.Tests\Nop.Tests.csproj
```

Or run the full solution test projects from Visual Studio Test Explorer.

---

## 8. Repository tooling (beyond the web app)

| Tool | Location | Purpose |
|------|----------|---------|
| Coverage Session Manager | `tools/CoverageSessionManager/` | Collect Cobertura coverage from a running Nop.Web process |
| Roslyn Symbol Index | `tools/RoslynSymbolIndex/` | Map coverage hits to C# methods and business modules |
| UI automation | `ui-automation/` | Selenium + Cucumber admin E2E tests |

These are documented in [UI-AUTOMATION-SETUP.md](./UI-AUTOMATION-SETUP.md) and [COVERAGE-MAPPING-SETUP-AND-RUN.md](./COVERAGE-MAPPING-SETUP-AND-RUN.md).

---

## 9. Common URLs and ports

| Service | Port | Context |
|---------|------|---------|
| Docker nopCommerce | 80 | Default `docker-compose` web |
| Windows Nop.Web (dev / coverage) | 5000 | Kestrel default; used by CSM and UI tests |
| Coverage Session Manager Host | 5055 | REST API for session and TC-window coverage |
| Postgres (coverage workflow) | 5433 | Published from WSL Docker container |

---

## 10. Troubleshooting

| Issue | Resolution |
|-------|------------|
| SDK version mismatch | Install .NET 10.0.100 or run `dotnet --info` and align with `global.json` |
| Install wizard loops | Check `App_Data/dataSettings.json` and database connectivity |
| Port 5000 in use | Stop other Kestrel instances or change URLs in `appsettings.json` |
| Docker web blocks coverage | Stop `nopcommerce` container before coverage runs (`wsl docker stop nopcommerce`) |
| Slow first coverage start | CSM rebuilds solution with coverage PDBs; allow several minutes |

---

## 11. External resources

- [nopCommerce documentation](https://docs.nopcommerce.com)
- [Official feature list](https://www.nopcommerce.com/features)
- [nopCommerce GitHub](https://github.com/nopSolutions/nopCommerce)
