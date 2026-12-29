# ⚡ Clean Architecture Enterprise Template (.NET 10)

> **The premier, production-ready ASP.NET Core solution template engineered with Clean Architecture principles, compile-time Source-Generated CQRS (100% Free MIT), Granular PBAC Security, Real-Time Notifications, Automated Audit Diffing, and an Enterprise MudBlazor UI.**

[![.NET 10.0](https://img.shields.io/badge/.NET-10.0-512BD4.svg?style=flat-square&logo=dotnet)](https://dotnet.microsoft.com/download)
[![License: MIT](https://img.shields.io/badge/License-MIT-22c55e.svg?style=flat-square)](https://github.com/MinimDev/dotnet-clean-architecture-template/blob/main/LICENSE)
[![CQRS: Source-Gen Mediator](https://img.shields.io/badge/CQRS-Mediator_(Source_Gen)-f97316.svg?style=flat-square)](https://github.com/martinothamar/Mediator)
[![Frontend: MudBlazor](https://img.shields.io/badge/Frontend-MudBlazor-7e6fff.svg?style=flat-square&logo=blazor)](https://mudblazor.com/)
[![ORM: EF Core 10](https://img.shields.io/badge/ORM-EF_Core_10-22c55e.svg?style=flat-square)](https://learn.microsoft.com/ef/core/)
[![NuGet](https://img.shields.io/nuget/v/Minimdev.CleanArchitecture.Template.svg?style=flat-square&logo=nuget&color=004880)](https://www.nuget.org/packages/Minimdev.CleanArchitecture.Template)
[![Tests: 100% Passing](https://img.shields.io/badge/Tests-106%2F106_Passing-brightgreen.svg?style=flat-square)](https://github.com/MinimDev/dotnet-clean-architecture-template/tree/main/tests)

---

## ⚡ Quickstart (Get Running in 60 Seconds)

Create a fully scaffolded, production-grade enterprise solution with a single CLI command:

```bash
# 1. Install template from NuGet
dotnet new install Minimdev.CleanArchitecture.Template

# 2. Scaffold your new enterprise solution (Full-Stack SQL Server default)
dotnet new cleanarch -n MyCompany.OrderService -o MyCompany.OrderService

# Or customize features & database on the fly:
# Example A: Lightweight REST API with PostgreSQL (no Blazor WebUI, no sample Product)
dotnet new cleanarch -n MyCompany.OrderApi --database postgresql --use-webui false --include-sample false

# Example B: Zero-config local SQLite starter without external brokers
dotnet new cleanarch -n MyCompany.QuickApp --database sqlite --use-messaging false

# 3. Enter project and run
cd MyCompany.OrderService
dotnet build
```

> **Prefer Visual Studio or Rider?** Open Visual Studio 2022/2026 or JetBrains Rider ➔ **Create New Project** ➔ Search for **"Clean Architecture Solution"** ➔ Choose your **Database Provider** and toggle optional modules via interactive checkboxes ➔ Click **Create**!

---

## 🧩 Template Parameters (`dotnet new cleanarch`)

Tailor every new project to its exact architectural footprint — unused projects, NuGet packages, permissions, and configuration blocks are cleanly stripped at scaffold time with zero dead code:

| CLI Flag | Short | Type | Default | Description |
| --- | --- | --- | --- | --- |
| `--database` | `-db` | `sqlserver` \| `postgresql` \| `sqlite` | `sqlserver` | Database provider for EF Core Persistence, Identity, Hangfire storage, and Docker Compose. |
| `--use-webui` | `-ui` | `bool` | `true` | Include the Blazor Server + MudBlazor interactive frontend (`CleanArchitecture.WebUI`). |
| `--include-sample` | `-s` | `bool` | `true` | Include the sample `Product` entity, CQRS handlers, REST controller, Blazor pages, and tests. Set `false` for a clean blank-slate project. |
| `--use-messaging` | `-msg` | `bool` | `true` | Include `CleanArchitecture.Infrastructure.Messaging` (MassTransit v8 Apache-2.0); falls back to in-process `NullEventBus` when `false`. |
| `--use-hangfire` | `-hf` | `bool` | `true` | Include Hangfire background jobs server, dashboard, `JobsController`, and `Permissions.Jobs`. |
| `--use-otel` | `-otel` | `bool` | `true` | Include OpenTelemetry tracing, metrics, and OTLP logging instrumentation. |
| `--include-docker` | `-dk` | `bool` | `true` | Include `Dockerfile`, `docker-compose.yml`, `.dockerignore`, and `.env.example`. |
| `--include-tests` | `-t` | `bool` | `true` | Include Domain Unit, Application Unit (Architecture), and Integration Test projects. |

---

## 🌟 Why Choose This Template?

Most Clean Architecture templates offer bare-bones skeletons with legacy reflection and mock implementations. **Minimdev Clean Architecture** is built from the ground up to be an **enterprise workhorse** that you can immediately take to production:

| Feature | Minimdev Clean Architecture v1.11.0 | Traditional Templates |
|---|---|---|
| **Modular Scaffolding** | 🧩 **8 Interactive Parameters** (`sqlserver` / `postgresql` / `sqlite`, optional WebUI, Messaging, Hangfire, OTel, Sample, Docker, Tests) | ❌ Rigid all-or-nothing monolith |
| **CQRS Dispatcher** | 🚀 **Source-Generated `Mediator`** (Compile-time, zero reflection, `ValueTask` zero-allocation, Native AOT ready) | 🐢 Reflection-heavy `MediatR` |
| **Licensing** | 🛡️ **100% Free & Open Source (MIT / Apache-2.0)** — Pinned to OSS MassTransit v8 & MIT Mediator, zero commercial license traps | ⚠️ MediatR v13+ / MassTransit v9+ commercial license requirements |
| **Pure Domain Layer** | 💎 **Zero External Package Dependencies** (`CleanArchitecture.Domain` has 0 NuGet packages) | ❌ Tied to 3rd-party `INotification` packages |
| **CQRS Data Access** | 🧭 **Strict Read/Write Split** (`IUnitOfWork` for Commands, read-only `IApplicationDbContext` for Queries — enforced by Architecture Tests) | ⚠️ Mixed DbContext & Repository calls without guardrails |
| **Production Security** | 🔒 **Hardened Defaults** (Startup JWT secret validation, per-IP rate limiting + lockout, user-scoped idempotency with SHA-256 payload hash, non-root Docker) | ❌ Hardcoded dev secrets & global rate limiters |
| **Authorization** | 🔐 **Granular PBAC (Permission-Based Access Control)** with dynamic policy provider & UI matrix | ❌ Hardcoded string roles (`[Authorize(Roles = "Admin")]`) |
| **Audit Trail** | 📜 **Automated JSON Property Diffing** (`OldValues` vs `NewValues`) with side-by-side WebUI diff modal | ❌ Basic timestamps only or none |
| **In-App Notifications** | 🔔 **Reactive State Management** with instant badge pulse & MassTransit/Hangfire triggers | ❌ Missing or raw WebSockets without state |
| **Interactive UI** | 🎨 **Modern MudBlazor Server** with Spotlight Command Palette (`Ctrl + K`), 6 theme presets, & breadcrumbs | ❌ Static Razor pages or no frontend |
| **API Documentation** | 📄 **100% Offline Scalar OpenAPI UI** (`scalar.min.js` bundled locally for air-gapped intranets) | ❌ Swagger dependent on public CDN assets |
| **Package Governance** | 📦 **Central Package Management** (`Directory.Packages.props` with transitive security pinning & CI vuln audit) | ⚠️ Scattered package versions across `.csproj` files |
| **Testing Pyramid** | 🧪 **106 Automated Tests** (Domain + Application Unit + Architecture + SQLite In-Memory Integration Tests) | ⚠️ Few or broken test suites |

---

## 🏛️ High-Level System Architecture

This solution strictly adheres to **Clean Architecture (Onion / Hexagonal)** dependency rules. Outer layers depend inward; the core domain knows nothing about frameworks, databases, or UI.

```text
                     ┌───────────────────────────────────────────────┐
                     │            CleanArchitecture.WebUI            │
                     │          (Blazor Server + MudBlazor)          │
                     └───────────────────────┬───────────────────────┘
                                             │ HTTP REST Client
                                             ▼
                     ┌───────────────────────────────────────────────┐
                     │            CleanArchitecture.WebAPI           │
                     │        (REST Controllers, Scalar, OTel)       │
                     └───┬───────────────┬───────────────┬───────┬───┘
                         │               │               │       │
                         ▼               ▼               ▼       ▼
    ┌────────────────────────┐ ┌───────────────────┐ ┌─────────┐ ┌───────────┐
    │ Persistence            │ │ Identity          │ │ Shared  │ │ Messaging │
    │ (EF Core 10, UoW)      │ │ (PBAC, JWT, Roles)│ │ (Tasks) │ │ (Events)  │
    └───────────┬────────────┘ └─────────┬─────────┘ └────┬────┘ └─────┬─────┘
                │                        │                │            │
                └────────────────────────┼────────────────┴────────────┘
                                         │ Implements Interfaces & Handlers
                                         ▼
                     ┌───────────────────────────────────────────────┐
                     │         CleanArchitecture.Application         │
                     │     (CQRS, Source-Gen Mediator, Pipelines)    │
                     └───────────────────────┬───────────────────────┘
                                             │ Depends Inward Only
                                             ▼
                     ┌───────────────────────────────────────────────┐
                     │            CleanArchitecture.Domain           │
                     │      (Pure Entities & Events — 0 Packages)    │
                     └───────────────────────────────────────────────┘
```

> 💡 **Tip:** You can also explore the interactive Mermaid diagram directly on [GitHub](https://github.com/MinimDev/dotnet-clean-architecture-template#high-level-system-architecture).

---

## 🏗️ Solution Structure

```text
YourProject/
├── src/
│   ├── Core/
│   │   ├── YourProject.Domain/                        # 💎 Pure Domain: Entities, Value Objects, Domain Events (Zero Package Dependencies!)
│   │   └── YourProject.Application/                   # ⚡ Application: CQRS Handlers, Pipeline Behaviours, FluentValidation, DTOs
│   ├── Infrastructure/
│   │   ├── YourProject.Infrastructure.Persistence/    # 🗄️ EF Core 10, Multi-DbContext, AuditableEntityInterceptor, Repositories
│   │   ├── YourProject.Infrastructure.Identity/       # 🔐 Identity: PBAC Engine, JWT TokenService, Refresh Token rotation
│   │   ├── YourProject.Infrastructure.Shared/         # 🛠️ Shared Services: Dynamic AppSettings, In-App Notifications, Hangfire Jobs
│   │   └── YourProject.Infrastructure.Messaging/      # 📨 MassTransit Event Bus: InMemory / RabbitMQ / ActiveMQ switchable
│   └── Presentation/
│       ├── YourProject.WebAPI/                        # 🚀 REST API: Versioning, Offline Scalar UI, Rate Limiting, OpenTelemetry
│       └── YourProject.WebUI/                         # 🎨 Blazor Server: MudBlazor UI, Command Palette (Ctrl+K), PBAC Matrix, Themes
├── tests/
│   ├── YourProject.Domain.UnitTests/                  # Domain invariant & business rule unit tests (12 tests)
│   ├── YourProject.Application.UnitTests/             # CQRS handler, pipeline & Architecture convention tests (38 tests)
│   └── YourProject.Application.IntegrationTests/      # End-to-end API, security & SQLite In-Memory tests (56 tests)
├── Directory.Build.props                              # Shared MSBuild target framework & compiler properties
├── Directory.Packages.props                           # Central Package Management (CPM) & transitive security pins
├── .env.example                                       # Environment variable template for Docker & Production secrets
├── docker-compose.yml                                 # Ready-to-run SQL Server, RabbitMQ, and API stack
├── Dockerfile                                         # Multi-stage non-root ($APP_UID) production container build
├── YourProject.sln
└── README.md
```

---

## ✨ Core Feature Highlights

### ⚡ 1. Compile-Time Source-Generated CQRS (Mediator)
* Powered by [`martinothamar/Mediator`](https://github.com/martinothamar/Mediator) under the **MIT License**.
* **Zero Runtime Reflection:** Handler discovery and pipeline generation happen during compilation via Roslyn Source Generators.
* **Low Allocation (`ValueTask`):** Handlers utilize `ValueTask<TResult>` to eliminate GC heap allocations on the hot path.
* **Full Pipeline Behaviours:**
  1. `IdempotencyBehaviour` — Short-circuits duplicate `POST/PUT/PATCH/DELETE` requests via `Idempotency-Key` HTTP headers, scoped per `{userId}:{RequestType}:{key}` with SHA-256 payload fingerprinting (`422` on payload mismatch) and per-key in-flight locking.
  2. `LoggingBehaviour` — Request logging and execution time tracking.
  3. `ValidationBehaviour` — Automatic input validation using FluentValidation.
  4. `DomainEventPublishingBehaviour` — Drains post-commit domain events queued by `ApplicationDbContext.SaveChangesAsync` and dispatches them to MassTransit.

### 🔐 2. Enterprise PBAC Security (Permission-Based Access Control)
* Replaces brittle role strings (`[Authorize(Roles = "Admin")]`) with granular permissions (`[HasPermission(Permissions.Products.Create)]`).
* **Dynamic Policy Synthesis:** `PermissionPolicyProvider` registers authorization policies on-demand.
* **Cached Evaluation:** `IPermissionService` caches permissions with `IMemoryCache` (15m TTL) with automatic invalidation.
* **Claims Enrichment:** Permissions are baked directly into JWT access token claims for zero database overhead during requests.
* **Superadmin Bypass:** Users in the `Admin` role automatically possess all system permissions.
* **Interactive Matrix UI:** Manage role permissions dynamically from the Blazor WebUI without redeploying code.

### 📜 3. Automated Audit Trail & Side-by-Side Diffing
* EF Core `AuditableEntityInterceptor` monitors entity state changes inside `ApplicationDbContext`.
* Captures user metadata (`UserId`, `UserName`), timestamps, affected columns, and full **JSON property snapshots (`OldValues` vs `NewValues`)**.
* Interactive WebUI modal provides side-by-side color-coded visual diff comparison for compliance and forensic auditing.

### 🔔 4. Centralized Reactive Notification Framework
* Unified in-app notification system supporting targeted personal alerts (`UserId`) and system-wide broadcast alerts.
* Built-in event-driven dispatching via MassTransit consumers and Hangfire background jobs.
* WebUI `NotificationStateService` provides instant reactive badge updates, pulse animations, and optimistic mark-as-read.

### 🛠️ 5. Dynamic Runtime App Settings & Feature Flags
* System settings stored in the database, queryable via `DbAppSettingsService`.
* In-memory cached with graceful fallback to `IConfiguration` (`appsettings.json`).
* Modify settings and toggle feature flags live from the WebUI admin dashboard without application restarts.

### 🎨 6. Modern MudBlazor Enterprise Shell
* **Spotlight Command Palette (`Ctrl + K` / `Cmd + K`):** Instant keyboard navigation across menus, features, docs, and quick actions.
* **Dynamic Route Breadcrumbs:** Auto-generated hierarchy bar for navigation context.
* **6 Enterprise Theme Presets:** Cobalt Blue, Emerald Green, Indigo Night, Deep Purple, Amber Sunset, and Crimson Red.
* **Shared Component Library:** Enterprise-grade reusable components (`PageHeader`, `EmptyState`, `ConfirmDeleteDialog`, `TableSkeleton`, `StatCard`).
* **Catalog View Switcher:** Instant toggle between interactive Grid Cards and structured Data Table views.

### 📄 7. Offline Scalar OpenAPI Documentation
* Modern interactive API explorer available at `/scalar/v1`.
* **100% Offline:** The JavaScript bundle (`scalar.min.js`) is served locally from `WebAPI/wwwroot`, ensuring complete reliability in isolated intranets, air-gapped networks, or secure enterprise VPCs.

### 🛡️ 8. Production Security Hardening & Package Governance (New in v1.10.0)
* **Fail-Fast JWT Secret Validation:** `JwtSecretValidator` blocks non-Development startup if `Jwt:Secret` is empty, shorter than 32 bytes, or left on the development placeholder.
* **Environment-Aware Seeding:** `IdentityDatabaseSeeder` provisions demo accounts (`admin@localhost`, `member@localhost`) strictly in `Development`, while `Production` provisions roles/permissions and an optional admin via `Seed__Admin__Email` & `Seed__Admin__Password`.
* **Per-Client IP Rate Limiting & Lockout:** Partitioned `auth` and `fixed` rate limiters per client IP (with `ForwardedHeaders` proxy support) prevent single-attacker global login DoS, paired with ASP.NET Identity account lockout (`5` failed attempts).
* **Sanitized Error Responses & `traceId`:** `ExceptionHandlingMiddleware` omits internal exception messages on HTTP 500 outside `Development` and attaches `traceId` correlation across all error responses.
* **Strict CQRS Data Access Split & Architecture Tests:** `Commands` mutate exclusively via `IUnitOfWork` + `IRepository<T>`, while `Queries` read via read-only `IApplicationDbContext` — automatically enforced in CI by reflection-based `DataAccessConventionTests`.
* **Central Package Management (CPM):** Unified NuGet versions and transitive security overrides in `Directory.Packages.props` with automated vulnerability auditing (`dotnet list package --vulnerable --include-transitive`) in GitHub Actions CI.
* **Clickable CLI Startup Banner:** Both WebAPI and WebUI print a clean clickable URL summary (`Scalar`, `Hangfire`, `Health`, `WebUI`) at the end of startup without noisy periodic OpenTelemetry console dumps.

---

## 🚀 Quick Start Guide

### Prerequisites
* [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0)
* Database engine matching your `--database` choice: **SQL Server** *(default)*, **PostgreSQL**, or **SQLite** *(zero setup)*
* Visual Studio 2022/2026, VS Code, or JetBrains Rider
* EF Core CLI tool *(optional, for manual CLI migrations)*: `dotnet tool install --global dotnet-ef`

### Step 1: Configure Connection Strings
Update your connection strings in `src/Presentation/YourProject.WebAPI/appsettings.Development.json` (used when running locally in `Development`) and `appsettings.json` (used as base/Production template):

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost\\SQLEXPRESS;Database=YourProjectDb_Dev;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true",
    "IdentityConnection": "Server=localhost\\SQLEXPRESS;Database=YourProjectIdentityDb_Dev;Trusted_Connection=True;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "Database": {
    "AutoMigrate": true
  }
}
```

* **SQL Server on Docker / Linux / macOS:** Replace `Trusted_Connection=True;` with `User Id=sa;Password=YourStrong@Password123;`.
* **PostgreSQL (`--database postgresql`):** `"Host=localhost;Port=5432;Database=YourProjectDb_Dev;Username=postgres;Password=postgres"`
* **SQLite (`--database sqlite`):** `"Data Source=YourProject_Dev.db"`

### Step 2: Database Migrations & Updating Databases

This solution isolates business data and security credentials into **two separate `DbContext`s** (and two separate databases by default):

1. **`ApplicationDbContext`** (`DefaultConnection`, project `YourProject.Infrastructure.Persistence`) — Business entities (e.g., `Products`), `AuditLogs`, `AppSettings`, `Notifications`.
2. **`IdentityDbContext`** (`IdentityConnection`, project `YourProject.Infrastructure.Identity`) — `AspNetUsers`, `AspNetRoles`, `RolePermissions`, `RefreshTokens`.

#### A. Automatic Startup Migration in `Development` (`Database:AutoMigrate`)
In `appsettings.Development.json`, `"Database": { "AutoMigrate": true }` is enabled by default (and set to `false` in `appsettings.json` for Production least-privilege safety). When you press **F5** or run `dotnet run` in `Development`:
* If compiled EF Core migrations exist for a `DbContext`, `WebAPI` automatically executes `Database.MigrateAsync()` on **both** `ApplicationDbContext` and `IdentityDbContext` before seeding roles and demo users.
* If no migrations exist yet (for example, right after scaffolding with `--database postgresql`, `--database sqlite`, or `--include-sample false`), `WebAPI` initializes the schema via `Database.EnsureCreatedAsync()`.

> **Important Tip for `--database postgresql`, `--database sqlite`, or `--include-sample false`:**  
> Pre-generated SQL Server migrations are excluded in those modes so you can generate clean native migrations for your chosen database and entities. Generate your initial migrations (**Section B** below) *before* running the app, or drop the temporary local dev `.db`/database once (`dotnet ef database drop`) before switching from `EnsureCreated` to `Migrate`.

#### B. Creating a New Migration (After Adding or Modifying Entities / Using ArchStudio)

Whenever you add or modify an entity (manually or via **MinimDev ArchStudio**), create a new migration:

**Option 1 — Using `.NET CLI` (from Solution Root):**
```bash
# 1. Create migration for ApplicationDbContext (business entities, audit, settings, notifications)
dotnet ef migrations add AddCustomerEntity \
  --project "src/Infrastructure/YourProject.Infrastructure.Persistence" \
  --startup-project "src/Presentation/YourProject.WebAPI" \
  --context ApplicationDbContext

# 2. (Only if you modified Identity models or initialized PostgreSQL/SQLite) Create migration for IdentityDbContext
dotnet ef migrations add InitialIdentity \
  --project "src/Infrastructure/YourProject.Infrastructure.Identity" \
  --startup-project "src/Presentation/YourProject.WebAPI" \
  --context IdentityDbContext
```

**Option 2 — Using Visual Studio Package Manager Console (PMC):**
1. Set **Startup Project** in Solution Explorer to `YourProject.WebAPI`.
2. Open **Tools ➔ NuGet Package Manager ➔ Package Manager Console**:
```powershell
# 1. For ApplicationDbContext: set PMC "Default project" dropdown to:
#    src\Infrastructure\YourProject.Infrastructure.Persistence
Add-Migration AddCustomerEntity -Context ApplicationDbContext

# 2. For IdentityDbContext (when needed): set PMC "Default project" dropdown to:
#    src\Infrastructure\YourProject.Infrastructure.Identity
Add-Migration InitialIdentity -Context IdentityDbContext
```

#### C. Applying Migrations (`Update-Database` / `dotnet ef database update`)

Because there are **two `DbContext`s**, manual database updates must be executed for **both** `ApplicationDbContext` and `IdentityDbContext`:

**Option 1 — Using `.NET CLI` (from Solution Root):**
```bash
# 1. Update Application Database (Products, AuditLogs, AppSettings, Notifications)
dotnet ef database update \
  --project "src/Infrastructure/YourProject.Infrastructure.Persistence" \
  --startup-project "src/Presentation/YourProject.WebAPI" \
  --context ApplicationDbContext

# 2. Update Identity Database (AspNetRoles, AspNetUsers, RolePermissions, RefreshTokens)
dotnet ef database update \
  --project "src/Infrastructure/YourProject.Infrastructure.Identity" \
  --startup-project "src/Presentation/YourProject.WebAPI" \
  --context IdentityDbContext
```

**Option 2 — Using Visual Studio Package Manager Console (PMC):**
```powershell
# 1. Set PMC "Default project" dropdown to: src\Infrastructure\YourProject.Infrastructure.Persistence
Update-Database -Context ApplicationDbContext

# 2. Set PMC "Default project" dropdown to: src\Infrastructure\YourProject.Infrastructure.Identity
Update-Database -Context IdentityDbContext
```

### Step 3: Run the Solution
Launch both the WebAPI and WebUI (each terminal prints a clean **Ctrl + Clickable** URL banner once ready):

```bash
# Terminal 1: Run WebAPI
dotnet run --project "src/Presentation/YourProject.WebAPI"

# Terminal 2: Run WebUI (Blazor)
dotnet run --project "src/Presentation/YourProject.WebUI"
```

```text
  ──────────────────────────────────────────────────────────────
  YourProject.WebAPI (Development) is ready!
  Listening on      : http://localhost:5136
  Scalar API Docs   : http://localhost:5136/scalar/v1
  Hangfire Dashboard: http://localhost:5136/hangfire
  Health Check      : http://localhost:5136/health
  ──────────────────────────────────────────────────────────────
```

### Step 4: Explore the Applications
* **Blazor WebUI:** `http://localhost:5263`
  * Default Admin *(Development only)*: `admin@localhost` / `Admin123!`
  * Default Member *(Development only)*: `member@localhost` / `Member123!`
* **WebAPI (Default HTTP `http://localhost:5136`):**
  * **Scalar API Docs:** `http://localhost:5136/scalar/v1`
  * **Hangfire Dashboard:** `http://localhost:5136/hangfire`
  * **Health Checks:** `http://localhost:5136/health`
  * *(Note: If launched with HTTPS profile `--launch-profile https`, use `https://localhost:7253/...`)*

---

## 📖 API Endpoints Reference

### 🔐 Authentication
| Method | Endpoint | Description | Rate Limit |
|---|---|---|---|
| `POST` | `/api/v1/Auth/register` | Register new user account *(togglable via `Registration:Enabled`)* | 10 req/min per IP |
| `POST` | `/api/v1/Auth/login` | Login, returns access + refresh token *(account lockout after 5 failures)* | 10 req/min per IP |
| `POST` | `/api/v1/Auth/refresh` | Rotate expired access token with valid refresh token | 10 req/min per IP |
| `POST` | `/api/v1/Auth/revoke` | Revoke refresh token and invalidate session | 10 req/min per IP |

### 📦 Products (Catalog Module)
| Method | Endpoint | Description | Required Permission |
|---|---|---|---|
| `GET` | `/api/v1/Products` | Paginated product list *(Output Cached: 30s)* | `Permissions.Products.View` |
| `GET` | `/api/v1/Products/{id}` | Get product details by ID | `Permissions.Products.View` |
| `POST` | `/api/v1/Products` | Create product *(Supports `Idempotency-Key`)* | `Permissions.Products.Create` |
| `PUT` | `/api/v1/Products/{id}` | Update product details | `Permissions.Products.Edit` |
| `DELETE` | `/api/v1/Products/{id}` | Logical soft-delete of product | `Permissions.Products.Delete` |

### 👥 Users & PBAC Authorization
| Method | Endpoint | Description | Required Permission |
|---|---|---|---|
| `GET` | `/api/v1/Users` | List all registered users and assigned roles | `Permissions.Users.View` |
| `PUT` | `/api/v1/Users/{email}/roles` | Assign role to user | `Permissions.Users.ManageRoles` |
| `GET` | `/api/v1/Users/permissions` | Retrieve all system permissions grouped by module | `Permissions.Users.View` |
| `GET` | `/api/v1/Users/roles/{role}/permissions` | Get active permissions for role | `Permissions.Users.View` |
| `PUT` | `/api/v1/Users/roles/{role}/permissions` | Update permissions assigned to role | `Permissions.Users.ManagePermissions` |

### ⚙️ App Settings & Feature Flags
| Method | Endpoint | Description | Required Permission |
|---|---|---|---|
| `GET` | `/api/v1/AppSettings` | Get all configuration settings | `Permissions.AppSettings.View` |
| `GET` | `/api/v1/AppSettings/{key}` | Get setting details by key | `Permissions.AppSettings.View` |
| `PUT` | `/api/v1/AppSettings/{key}` | Update runtime setting value | `Permissions.AppSettings.Edit` |

### 🔔 In-App Notifications
| Method | Endpoint | Description |
|---|---|---|
| `GET` | `/api/v1/Notifications` | Get paginated user notifications |
| `GET` | `/api/v1/Notifications/unread-count` | Get total unread notifications count |
| `PATCH` | `/api/v1/Notifications/{id}/read` | Mark single notification as read |
| `PATCH` | `/api/v1/Notifications/read-all` | Mark all notifications as read |

### 📜 Audit Logs
| Method | Endpoint | Description | Required Permission |
|---|---|---|---|
| `GET` | `/api/v1/AuditLogs` | Filterable mutation audit trail (Entity, Action, Date, User) | `Permissions.AuditLogs.View` |

### ⏱️ Background Jobs (Hangfire)
| Method | Endpoint | Description | Required Permission |
|---|---|---|---|
| `POST` | `/api/v1/Jobs/fire-and-forget` | Enqueue an immediate background job | `Permissions.Jobs.Manage` |
| `POST` | `/api/v1/Jobs/delayed` | Schedule a delayed background job | `Permissions.Jobs.Manage` |
| `POST` | `/api/v1/Jobs/recurring` | Register or update a daily recurring CRON job | `Permissions.Jobs.Manage` |
| `POST` | `/api/v1/Jobs/recurring/trigger` | Trigger a registered recurring job immediately | `Permissions.Jobs.Manage` |

---

## 🛠️ How to Add a New Feature (CQRS Guide)

Adding a use case follows the strict CQRS Read/Write convention enforced by `DataAccessConventionTests`:

### 1. Create Pure Entity (Domain)
```csharp
// src/Core/YourProject.Domain/Entities/Customer.cs
public class Customer : BaseAuditableEntity, ISoftDeletable
{
    public string Name { get; private set; } = string.Empty;
    public string Email { get; private set; } = string.Empty;

    public bool IsDeleted { get; set; }
    public DateTime? DeletedAt { get; set; }
    public string? DeletedBy { get; set; }

    private Customer() { }

    public static Customer Create(string name, string email)
    {
        if (string.IsNullOrWhiteSpace(name))
            throw new DomainException("Customer name cannot be empty.");

        var customer = new Customer { Name = name.Trim(), Email = email.Trim() };
        customer.AddDomainEvent(new CustomerCreatedEvent(customer.Id, customer.Name));
        return customer;
    }
}
```

### 2. Write Side — Define Command & Handler via `IUnitOfWork` (Application)
```csharp
// src/Core/YourProject.Application/Features/Customers/Commands/CreateCustomer/CreateCustomerCommand.cs
using Mediator;
using YourProject.Application.Common.Interfaces;
using YourProject.Application.Common.Models;
using YourProject.Domain.Entities;
using YourProject.Domain.Exceptions;

public record CreateCustomerCommand(string Name, string Email) : IRequest<Result<Guid>>;

public class CreateCustomerCommandHandler : IRequestHandler<CreateCustomerCommand, Result<Guid>>
{
    private readonly IUnitOfWork _unitOfWork;

    public CreateCustomerCommandHandler(IUnitOfWork unitOfWork) => _unitOfWork = unitOfWork;

    public async ValueTask<Result<Guid>> Handle(CreateCustomerCommand request, CancellationToken ct)
    {
        try
        {
            var customer = Customer.Create(request.Name, request.Email);
            _unitOfWork.Repository<Customer>().Add(customer);
            await _unitOfWork.SaveChangesAsync(ct);

            return Result<Guid>.Success(customer.Id);
        }
        catch (DomainException ex)
        {
            return Result<Guid>.Failure(ex.Message);
        }
    }
}
```

### 3. Read Side — Define Query & Handler via Read-Only `IApplicationDbContext` (Application)
```csharp
// src/Core/YourProject.Application/Features/Customers/Queries/GetCustomers/GetCustomersQuery.cs
using Mapster;
using Mediator;
using Microsoft.EntityFrameworkCore;
using YourProject.Application.Common.Interfaces;
using YourProject.Application.Common.Models;

public record CustomerDto(Guid Id, string Name, string Email);
public record GetCustomersQuery(int PageNumber = 1, int PageSize = 10) : IRequest<Result<PaginatedList<CustomerDto>>>;

public class GetCustomersQueryHandler : IRequestHandler<GetCustomersQuery, Result<PaginatedList<CustomerDto>>>
{
    private readonly IApplicationDbContext _context;

    public GetCustomersQueryHandler(IApplicationDbContext context) => _context = context;

    public async ValueTask<Result<PaginatedList<CustomerDto>>> Handle(GetCustomersQuery request, CancellationToken ct)
    {
        var dtos = _context.Customers
            .AsNoTracking()
            .OrderBy(c => c.Name)
            .ProjectToType<CustomerDto>();

        var page = await PaginatedList<CustomerDto>.CreateAsync(dtos, request.PageNumber, request.PageSize);
        return Result<PaginatedList<CustomerDto>>.Success(page);
    }
}
```

### 4. Expose via Controller (Presentation)
```csharp
// src/Presentation/YourProject.WebAPI/Controllers/CustomersController.cs
using Mediator;

[Authorize]
[ApiController]
[ApiVersion("1.0")]
[Route("api/v{version:apiVersion}/[controller]")]
[EnableRateLimiting("fixed")]
public class CustomersController : ControllerBase
{
    private readonly IMediator _mediator;

    public CustomersController(IMediator mediator) => _mediator = mediator;

    [HttpPost]
    [HasPermission(Permissions.Customers.Create)]
    public async Task<IActionResult> Create([FromBody] CreateCustomerCommand command)
    {
        var result = await _mediator.Send(command);
        return result.IsSuccess ? Ok(result) : BadRequest(result);
    }
}
```

### 5. Switchable Messaging (Optional)
If you need asynchronous reactions, MassTransit will automatically discover and register your consumers:
```csharp
public sealed class CustomerCreatedConsumer : IConsumer<CustomerCreatedEvent>
{
    public Task Consume(ConsumeContext<CustomerCreatedEvent> context)
    {
        // React asynchronously (e.g., send welcome email)
        return Task.CompletedTask;
    }
}
```

---

## 🐳 Docker Stack

Spin up the entire solution including SQL Server and the WebAPI with a single command:

```bash
# 1. Copy environment variables template and configure secrets
cp .env.example .env

# 2. Start all containers in the background
docker-compose up -d

# 3. Check running status
docker-compose ps

# 4. Stop containers
docker-compose down
```

The WebAPI will be reachable at `http://localhost:8080`.

---

## 🔒 Security & Runtime Configuration Reference

| Setting / Env Var | Development Default | Production Default | Purpose |
|---|---|---|---|
| `Jwt:Secret` (`Jwt__Secret`) | Placeholder in `appsettings.Development.json` | **Required** (`>= 32` bytes, non-placeholder) | Validated at startup by `JwtSecretValidator` |
| `Database:AutoMigrate` | `true` | `false` *(least-privilege)* | Auto-applies pending `ApplicationDbContext` & `IdentityDbContext` migrations at startup before seeding |
| `Seed:Admin:Email` & `Seed:Admin:Password` | Seeds demo `admin@localhost` & `member@localhost` | Not seeded unless configured | Prevents default credentials in production (`IdentityDatabaseSeeder`) |
| `Registration:Enabled` | `true` | `true` *(set `false` for internal apps)* | Controls public `/api/v1/Auth/register` endpoint (`403` when disabled) |
| `Identity:Lockout:MaxFailedAccessAttempts` | `5` (`15m` duration) | `5` (`15m` duration) | Protects accounts against credential stuffing / brute-force |
| `RateLimiting:Auth:PermitLimit` | `10` req/min **per IP** | `10` req/min **per IP** | Per-client IP partition (prevents global login DoS) |
| `ForwardedHeaders:KnownProxies` | Loopback only | Loopback + configured proxy IPs | Safely resolves client IP behind reverse proxies |
| `Hangfire:AutoCreateDatabase` | `true` | `false` *(least-privilege)* | Parameterized `CREATE DATABASE` bootstrap |
| `Hangfire:Dashboard:Enabled` | `true` *(local-only filter)* | `false` | Controls `/hangfire` dashboard exposure |
| `OpenTelemetry:EnableConsoleExporter` | `false` | `false` | Opt-in raw OTel console metric/log dumps (keeps CLI output clean) |

---

## 🧪 Automated Testing

The template comes equipped with a comprehensive testing pyramid (Domain, Application Unit, Architecture, and End-to-End Integration suites):

```bash
# Run all 106 tests across Domain, Application, Architecture, and Integration suites
dotnet test

# Run tests with detailed test execution report
dotnet test --logger "console;verbosity=detailed"
```

> **Zero Database Required for Tests:** Integration tests use `CustomWebApplicationFactory` with SQLite in-memory, allowing full end-to-end HTTP request testing inside CI/CD pipelines without provisioning external database servers.

---

## 📦 Publishing the NuGet Template

To pack and publish this template to NuGet:

```powershell
# Using the automated publishing script
.\publish.ps1 -ApiKey "your-nuget-api-key"
```

For complete release workflow steps and GitHub tag protection policies, see the **[Release Process Guide](https://github.com/MinimDev/dotnet-clean-architecture-template/blob/main/docs/RELEASE_PROCESS.md)**.

---

## 📄 License

This project is licensed under the **MIT License** — you are free to use, modify, and distribute it for both open-source and commercial enterprise projects without royalty or restriction. See [LICENSE](https://github.com/MinimDev/dotnet-clean-architecture-template/blob/main/LICENSE) for details.

---

**Built with ❤️ by [MinimDev](https://github.com/MinimDev)**  
*Star ⭐ this repository if it helped accelerate your .NET development!*
