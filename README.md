# Industrial Maintenance Plan Generator

[![CI](https://github.com/Abner-Abreu/Industrial-Maintenance-Plan-Generator/actions/workflows/ci.yml/badge.svg)](https://github.com/Abner-Abreu/Industrial-Maintenance-Plan-Generator/actions/workflows/ci.yml)
![.NET](https://img.shields.io/badge/.NET-10.0-512BD4)
![Tests](https://img.shields.io/badge/tests-789%20passing-brightgreen)

**Rivendel** is a web application that generates, validates, and tracks preventive maintenance plans for industrial production lines. Technicians compose plans from a bank of maintenance tasks using a coverage-aware selection algorithm, plant managers validate them, operators execute the assigned tasks, and non-compliant executions trigger a technician reinspection workflow — all backed by live sensor telemetry.

---

## Table of contents

- [Features](#features)
- [Technology stack](#technology-stack)
- [Architecture](#architecture)
- [Getting started](#getting-started)
- [Demo accounts](#demo-accounts)
- [Roles and permissions](#roles-and-permissions)
- [Application tour](#application-tour)
- [Plan generation algorithm](#plan-generation-algorithm)
- [Telemetry pipeline](#telemetry-pipeline)
- [Reports and PDF export](#reports-and-pdf-export)
- [Configuration](#configuration)
- [Testing](#testing)
- [Continuous integration](#continuous-integration)

## Features

- **Plan generation (Technician)** — previews and creates maintenance plans by mixing preventive, corrective, and predictive tasks from the task bank, with configurable type proportions, minimum criticality, and equipment-system coverage targets.
- **Plan validation (Plant Manager)** — reviews generated plans, approves or rejects them with observations, and requests a new plan when criteria are not met.
- **Task execution (Operator)** — sees the plans assigned for the day and records task executions with observations.
- **Reinspections (Operator + Technician)** — when an execution is not compliant, the operator requests a reinspection; the assigned (or any authorized) technician starts it, records the manual result, and moves it through *Pending → In progress → Completed*.
- **Equipment monitoring (Operator + Technician)** — consults temperature, vibration, and pressure sensor readings per line/equipment/sensor, with a cached equipment operating status.
- **Reports (all management roles)** — eight analytical reports (generated plans, most executed tasks, operator performance, criticality correlation, plan comparison, etc.), exportable to PDF.
- **Administration** — user management with per-line permissions, production line and equipment registry, and reference catalogs (shifts, criticalities, sensor types).

## Technology stack

| Layer | Technology |
| --- | --- |
| Frontend | Blazor WebAssembly (.NET 10), Bootstrap, LucideBlazor icons, Blazored.LocalStorage |
| Backend | ASP.NET Core minimal APIs, Blazor Server host (WASM prerendering disabled) |
| Relational data | PostgreSQL 19 + EF Core 10 (Npgsql), code-first migrations |
| Telemetry data | MongoDB (sensor readings + equipment status cache with TTL index) |
| Auth | JWT bearer tokens (HMAC-SHA256), PBKDF2 password hashing (600,000 iterations) |
| PDF | QuestPDF (server-side table and report exporters) |
| Testing | xUnit 2.9, Moq, NSubstitute, Coverlet |

## Architecture

The solution follows a clean-architecture layout where dependencies point inward toward `Domain`. Solid arrows show how a request flows at runtime; dashed arrows show project references. `Web.Server` is the DI composition root: it registers the application services and the `Data.*` implementations behind the repository interfaces declared in `Domain`.

```mermaid
flowchart TB
    subgraph Web["IndustrialPlanGenerator.Web"]
        direction LR
        Client["<b>Web.Client</b><br>Blazor WASM UI: pages,<br>client services, JWT auth state"]
        Server["<b>Web.Server</b><br>ASP.NET Core host: minimal API<br>endpoints, JWT auth, DI root"]
        Client <-->|"HTTP (JSON + JWT)"| Server
    end

    Services["<b>IndustrialPlanGenerator.Services</b><br>Business logic, plan-selection<br>strategies, access policies"]

    subgraph Data["IndustrialPlanGenerator.Data"]
        direction LR
        PostgresData["<b>Data.Postgres</b><br>EF Core: AppDbContext,<br>UnitOfWork, repositories, migrations"]
        MongoData["<b>Data.Mongo</b><br>Telemetry repositories,<br>index initializer"]
    end

    PG[("PostgreSQL<br>relational core")]
    MG[("MongoDB<br>telemetry")]

    Domain["<b>IndustrialPlanGenerator.Domain</b><br>Entities, enums, value objects,<br>repository interfaces, business rules<br><i>zero dependencies</i>"]

    Client -.->|"project reference (DTOs only)"| Services
    Server --> Services
    Server -->|"DI registration"| PostgresData
    Server -->|"DI registration"| MongoData
    Services -.->|"uses via interfaces"| PostgresData
    Services -.->|"uses via interfaces"| MongoData
    PostgresData --> PG
    MongoData --> MG

    Services -.-> Domain
    PostgresData -.-> Domain
    MongoData -.-> Domain
```

| Project | Purpose |
| --- | --- |
| `src/IndustrialPlanGenerator.Domain` | Entities, enums, value objects (e.g. `PlanGenerationParameters`), business-rule constants, repository interfaces. Zero external dependencies. |
| `src/IndustrialPlanGenerator.Services` | Application services (auth, users, lines, plans, executions, validations, reinspections, reports, telemetry) and the plan-selection strategies. |
| `src/IndustrialPlanGenerator.Data/IndustrialPlanGenerator.Data.Postgres` | EF Core `AppDbContext`, 24 entity configurations, 15 repositories, `UnitOfWork`, migrations. |
| `src/IndustrialPlanGenerator.Data/IndustrialPlanGenerator.Data.Mongo` | Telemetry repositories and a hosted index initializer (query + TTL indexes). |
| `src/IndustrialPlanGenerator.Web/IndustrialPlanGenerator.Web.Server` | ASP.NET Core host: minimal API endpoints, JWT authentication/authorization policies, ProblemDetails exception mapping, and the development database seeder. |
| `src/IndustrialPlanGenerator.Web/IndustrialPlanGenerator.Web.Client` | Blazor WASM UI: pages, reusable components (sortable table, skeletons), per-feature client services with mock counterparts for offline development. |
| `src/IndustrialPlanGenerator.Tests` | xUnit test suite for domain, services, access policies, and client services. |

## Getting started

### Prerequisites

- [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
- [Docker](https://www.docker.com/) (for PostgreSQL and MongoDB)

### 1. Configure the environment

```bash
cp .env.example .env
```

Then edit `.env` to change database credentials, connection strings, or the JWT signing key (see [Configuration](#configuration)). The file is git-ignored, so local secrets never reach the repository. If you skip this step, the defaults from `appsettings.Development.json` are used.

### 2. Start the databases

```bash
docker compose up -d
```

This starts:

- **PostgreSQL 19** on `localhost:5432` — database, user, and password taken from the `POSTGRES_*` variables in `.env` (defaults: `industrial_maintenance`, `postgres`/`postgres`).
- **MongoDB** on `localhost:27017`.

### 3. Run the application

### 2. Run the application

```bash
dotnet run --project src/IndustrialPlanGenerator.Web/IndustrialPlanGenerator.Web.Server
```

Then open **<https://localhost:7203>** (or <http://localhost:5101>).

On first start in the Development environment, the app automatically:

1. Applies all EF Core migrations.
2. Seeds reference data: shifts, two production lines (*Line A – Assembly*, *Line B – Packaging*), five equipment systems, eleven sensors, eleven maintenance tasks, sample plans, validations, assignments, executions, and reinspections.
3. Seeds 24 hours of sensor readings (20-second interval) into MongoDB.
4. Creates the demo users listed below.

### 4. Log in

Use any of the demo accounts — all share the password **`Test123!`**.

## Demo accounts

| Username | Role | Notes |
| --- | --- | --- |
| `admin` | Administrator | User, line, catalog, and assignment management |
| `technician` | Technician | Mechanical maintenance; generates and manages plans |
| `supporttech` | Technician | Electrical systems; used as a support technician in seeded reinspections |
| `operator` | Operator | Morning shift; executes assigned plans, requests reinspections |
| `plantmanager` | Plant Manager | Validates generated plans, consults reports |

> These credentials are created by the development seeder only. Change the JWT signing key before any real deployment (see [Configuration](#configuration)).

## Roles and permissions

Authorization is enforced on both sides: server endpoints declare role policies per route, and the client shows/hides navigation and actions via `AuthorizeView`.

| Capability | Administrator | Technician | Operator | Plant Manager |
| --- | :-: | :-: | :-: | :-: |
| Manage users and per-line permissions | ✅ | | | |
| Manage lines, equipment, and catalogs | ✅ | | | |
| Manage maintenance task bank | ✅ | ✅ | | |
| Generate maintenance plans | | ✅¹ | | |
| Validate plans | | | | ✅ |
| Consult plans and traceability | | ✅ | | ✅ |
| Manage plan assignments | ✅ | | | |
| Execute assigned tasks | | | ✅ | |
| Request reinspections | | | ✅ | |
| Reinspect and record results | | ✅² | | |
| Equipment monitoring | | ✅ | ✅ | |
| Reports and PDF export | ✅ | ✅ | | ✅ |

¹ The technician needs **Generate** permission on the line. ² The technician needs **Validate** permission on the line, or must be the reinspection's assigned support technician.

## Application tour

| Route | Page | Description |
| --- | --- | --- |
| `/login` | Login | Single entry point for all roles. |
| `/plan-generator` | Plan Generator | Line selector, task pool, generation parameters, and plan preview before saving. |
| `/plan-review` | Plan Review | Pending-plans queue with the validation form; history of validated plans. |
| `/line-plans` | Line Plans | Read-only master–detail view of a line's plans and their traceability. |
| `/my-plans` | My Plans | Operator's daily assignments and task execution recording. |
| `/re-inspections` | Re-inspections | Reinspection requests and the technician's result workflow. |
| `/monitoring` | Equipment Monitoring | Line → equipment → sensor telemetry charts and operating status. |
| `/reports` | Reports | Eight analytical reports grouped *by line* and *across lines*, with PDF export. |
| `/task-bank` | Task Bank | Maintenance task catalog with filters, duplicate marking, and PDF export. |
| `/assignations` | Assignations | Assignment of validated plans to operators. |
| `/lines` · `/catalogs` · `/admin` | Administration | Lines, reference catalogs, and users. |

## Plan generation algorithm

The generator composes a plan from the task bank using a **strategy pattern** (`ISelectionTask` implementations resolved by `SelectFactory`):

- **Type & coverage strategy** (default) — greedily picks tasks that best close the gap between the *desired* and *achieved* proportion of each maintenance type (preventive / corrective / predictive), breaking ties by: systems not yet covered (coverage target), then higher criticality, then task id for determinism.
- **Criticality-priority strategy** — orders tasks by criticality (descending) and takes the requested amount.

Generation parameters (validated value object `PlanGenerationParameters`):

- Proportions of preventive, corrective, and predictive tasks — must sum to 1.
- Minimum equipment-system coverage (0–1) and minimum criticality.
- Total number of tasks (max 100 per plan).

After selection, a criteria check evaluates whether the plan satisfies the minimum task count, criticality floor, and coverage target, storing the achieved proportions and an `AllCriteriaMet` flag alongside the plan (which starts in the `Generated` state and must be validated by a plant manager before assignment).

## Telemetry pipeline

- Sensor readings are stored in MongoDB (`sensor_readings`) with unique `(sensor, timestamp)` integrity and query indexes for equipment, line, and sensor timelines.
- The latest operating status of each equipment is cached in the `equipment_statuses` collection (24h TTL index, 5-minute in-memory cache TTL) so the monitoring dashboard stays fast without re-aggregating raw readings.

## Reports and PDF export

Reports are computed by the `ReportService` and returned as JSON; any visible table can be exported. PDF generation runs server-side with QuestPDF (WebAssembly cannot host QuestPDF):

- `POST /api/table/pdf` — generic exporter for any client table snapshot (task bank, plans, executions, validations).
- `POST /api/reports/comparison/pdf` — dedicated exporter for the plan-comparison report.

Built-in reports: generated plans, most-executed tasks, validated plans, operator performance, plan comparison, criticality correlation, unfulfilled tasks, and reinspection-vs-shift analysis.

## Configuration

Configuration uses the standard ASP.NET Core precedence: **real environment variables > `.env` file > `appsettings.{Environment}.json` > `appsettings.json`**.

For local development, copy [`.env.example`](.env.example) to `.env` and edit it — `POSTGRES_*` values configure the Docker containers, and the `__`-style keys (`ConnectionStrings__Postgres`, `Jwt__Key`, …) override the application settings. `.env` is git-ignored; real secrets (CI, containers, hosting) are provided as plain environment variables. `Web.Server` also supports `dotnet user-secrets` as an alternative.

Settings live in `src/IndustrialPlanGenerator.Web/IndustrialPlanGenerator.Web.Server/appsettings.Development.json`:

| Key | `.env` variable | Dev default |
| --- | --- | --- |
| `ConnectionStrings:Postgres` | `ConnectionStrings__Postgres` | `Host=localhost;Database=industrial_maintenance;Username=postgres;Password=postgres` |
| `ConnectionStrings:Mongo` | `ConnectionStrings__Mongo` | `mongodb://localhost:27017` |
| `Mongo:Database` | `Mongo__Database` | `industrial_maintenance_telemetry` |
| `Jwt:Key` | `Jwt__Key` | dev placeholder — **must have ≥ 32 chars, validated at startup; override in production** |
| `Jwt:Issuer` / `Jwt:Audience` | `Jwt__Issuer` / `Jwt__Audience` | `IndustrialPlanGenerator` / `IndustrialPlanGenerator.Web` |
| `Jwt:ExpirationMinutes` | `Jwt__ExpirationMinutes` | `60` |
| — (compose-only) | `POSTGRES_USER` / `POSTGRES_PASSWORD` / `POSTGRES_DB` | `postgres` / `postgres` / `industrial_maintenance` |

## Testing

```bash
dotnet test src/IndustrialPlanGenerator.Tests
```

The suite (~790 tests) covers the domain (entities, enums, value objects, business constants), application services (users, lines, access policies, plans, reinspections, reports), and the Blazor client services (HTTP behavior with stubbed handlers, JWT auth-state parsing). Mock services in the client also allow running the UI without any backend.

## Continuous integration

`.github/workflows/ci.yml` runs on every push to `main`, `develop`, or `feature/**` and on PRs targeting `main`/`develop`:

1. .NET 10 setup
2. `dotnet restore`
3. `dotnet build --no-restore`
4. `dotnet test --no-build`
