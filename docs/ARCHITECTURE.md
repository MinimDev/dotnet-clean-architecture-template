# 🏛️ Architecture & System Design Documentation

This document describes the technical architecture, design principles, layer dependency rules, design patterns, and data flow for the **Clean Architecture Template Solution (.NET 10)**.

---

## 📑 Table of Contents
1. [Architectural Principles](#1-architectural-principles)
2. [Solution Diagram & Dependency Rules](#2-solution-diagram--dependency-rules)
3. [Layer Breakdown & Responsibilities](#3-layer-breakdown--responsibilities)
   - [Core: Domain](#a-core--cleanarchitecturedomain)
   - [Core: Application](#b-core--cleanarchitectureapplication)
   - [Infrastructure: Persistence](#c-infrastructure--cleanarchitectureinfrastructurepersistence)
   - [Infrastructure: Identity & PBAC](#d-infrastructure--cleanarchitectureinfrastructureidentity)
   - [Infrastructure: Shared Services](#e-infrastructure--cleanarchitectureinfrastructureshared)
   - [Infrastructure: Messaging](#f-infrastructure--cleanarchitectureinfrastructuremessaging)
   - [Presentation: WebAPI](#g-presentation--cleanarchitecturewebapi)
   - [Presentation: WebUI (Blazor Server)](#h-presentation--cleanarchitecturewebui)
4. [Key Design Patterns & Cross-Cutting Concerns](#4-key-design-patterns--cross-cutting-concerns)
   - [CQRS & Mediator Pipeline Behaviours](#a-cqrs--mediator-pipeline-behaviours)
   - [Audit Trail & Mutation Diffing Interceptor](#b-audit-trail--mutation-diffing-interceptor)
   - [Permission-Based Access Control (PBAC) Engine](#c-permission-based-access-control-pbac-engine)
   - [Dynamic Runtime App Settings & Feature Flags](#d-dynamic-runtime-app-settings--feature-flags)
   - [Idempotency & Double-Submit Protection](#e-idempotency--double-submit-protection)
   - [In-App Notification Framework](#f-in-app-notification-framework)
   - [ADR: CQRS Data Access Convention](#g-adr-cqrs-data-access-convention-iunitofwork-vs-iapplicationdbcontext)
   - [Production Security & Runtime Hardening (v1.10.0)](#h-production-security--runtime-hardening-v1100)
5. [Database Strategy & Multi-DbContext Architecture](#5-database-strategy--multi-dbcontext-architecture)
6. [Observability, CLI Startup Banner & API Documentation](#6-observability-cli-startup-banner--api-documentation)
7. [Testing Strategy](#7-testing-strategy)
8. [Package Governance & Container Hardening](#8-package-governance--container-hardening)
9. [NuGet Template Distribution](#9-nuget-template-distribution)

---

## 1. Architectural Principles

This solution is designed following the tenets of **Clean Architecture (Onion / Hexagonal Architecture)**:

- **Framework Independence:** The business core does not depend on external frameworks, UI libraries, or database engines.
- **Dependency Rule:** Code dependencies only point inward (*Inward Dependency*). Inner layers know nothing about outer layers.
- **Domain-Driven Design (DDD) Lite:** Entities encapsulate enterprise business rules and emit *Domain Events*.
- **CQRS (Command Query Responsibility Segregation):** Strict separation between state mutation operations (*Commands*) and read-only queries (*Queries*).
- **Result Pattern:** Explicit business failure modeling without relying on expensive exception flows.

---

## 2. Solution Diagram & Dependency Rules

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

<details>
<summary><b>📊 Click to view Mermaid Interactive Diagram</b></summary>

```mermaid
flowchart TD
    WebUI["CleanArchitecture.WebUI<br/>(Blazor Server + MudBlazor)"] -->|"HTTP REST Client"| WebAPI["CleanArchitecture.WebAPI<br/>(Controllers, Scalar, OTel)"]

    WebAPI --> Application["CleanArchitecture.Application<br/>(CQRS, Mediator, Pipelines)"]
    WebAPI --> Persistence["CleanArchitecture.Infrastructure.Persistence<br/>(EF Core 10, Interceptors, UoW)"]
    WebAPI --> Identity["CleanArchitecture.Infrastructure.Identity<br/>(ASP.NET Identity, PBAC, JWT)"]
    WebAPI --> Shared["CleanArchitecture.Infrastructure.Shared<br/>(Settings, Notification, Hangfire)"]
    WebAPI --> Messaging["CleanArchitecture.Infrastructure.Messaging<br/>(MassTransit Event Bus)"]

    Persistence --> Application
    Identity --> Application
    Shared --> Application
    Messaging --> Application

    Persistence --> Domain["CleanArchitecture.Domain<br/>(Pure Entities, Events — 0 Packages)"]
    Identity --> Domain
    Shared --> Domain
    Messaging --> Domain
    Application --> Domain
```

</details>

---

## 3. Layer Breakdown & Responsibilities

### A. Core: [`CleanArchitecture.Domain`](../src/Core/CleanArchitecture.Domain)
The innermost layer with zero dependencies on third-party packages or other solution projects.
- **Entities:**
  - [`Product`](../src/Core/CleanArchitecture.Domain/Entities/Product.cs): Catalog business entity with status validation, pricing rules, and `ProductCreatedEvent` domain event.
  - [`AppSetting`](../src/Core/CleanArchitecture.Domain/Entities/AppSetting.cs): Dynamic runtime configuration and database-backed feature flags.
  - [`AuditLog`](../src/Core/CleanArchitecture.Domain/Entities/AuditLog.cs): Historical data modification records capturing before vs after values (JSON diff).
  - [`Notification`](../src/Core/CleanArchitecture.Domain/Entities/Notification.cs): In-app notification entity supporting user-targeted or system-wide broadcast alerts.
- **Common:**
  - [`BaseEntity`](../src/Core/CleanArchitecture.Domain/Common/BaseEntity.cs): Generic `Id` identifier and domain event staging collection.
  - [`BaseAuditableEntity`](../src/Core/CleanArchitecture.Domain/Common/BaseAuditableEntity.cs): Audit metadata fields (`CreatedAt`, `CreatedBy`, `ModifiedAt`, `ModifiedBy`).
  - [`ISoftDeletable`](../src/Core/CleanArchitecture.Domain/Common/ISoftDeletable.cs): Logical deletion contract (`IsDeleted`, `DeletedAt`, `DeletedBy`).

### B. Core: [`CleanArchitecture.Application`](../src/Core/CleanArchitecture.Application)
Defines application use cases and orchestrates business execution flow.
- **CQRS Handlers:** Organized modularly under `Features/` (`AppSettings`, `AuditLogs`, `Notifications`, `Products`). Each feature contains dedicated `Commands/` and `Queries/`.
- **Pipeline Behaviours (Mediator):** Intercepts every request consistently (Logging, Validation, Idempotency, Event Dispatching).
- **Abstractions (Interfaces):**
  - [`IApplicationDbContext`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IApplicationDbContext.cs): Read-only EF Core `DbSet` query contract for CQRS `Queries` (intentionally does not expose `SaveChangesAsync`).
  - [`IUnitOfWork`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IUnitOfWork.cs) & [`IRepository<T>`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IRepository.cs): Transactional write-side contract and post-commit domain event drain for CQRS `Commands`.
  - [`IPermissionService`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IPermissionService.cs): Granular permission evaluation contract.
  - [`INotificationService`](../src/Core/CleanArchitecture.Application/Common/Interfaces/INotificationService.cs): User alert delivery contract.
  - [`IAppSettingsService`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IAppSettingsService.cs): Cached runtime configuration provider.
  - [`IEventBus`](../src/Core/CleanArchitecture.Application/Common/Interfaces/IEventBus.cs): Asynchronous messaging bus contract.

### C. Infrastructure: [`CleanArchitecture.Infrastructure.Persistence`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence)
Entity Framework Core 10 data access implementation for SQL Server.
- [`ApplicationDbContext`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/ApplicationDbContext.cs): Configures `DbSet`, global query filters for `ISoftDeletable`, and fluent Entity Type Configurations.
- [`AuditableEntityInterceptor`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/Interceptors/AuditableEntityInterceptor.cs): EF Core SaveChanges interceptor that automatically populates audit metadata and captures in-depth JSON mutation diffs.
- [`UnitOfWork`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/UnitOfWork.cs) & [`Repository<T>`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/Repository.cs): Decouples EF Core DbContext from application use cases.

### D. Infrastructure: [`CleanArchitecture.Infrastructure.Identity`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity)
User identity management, JWT token services, and Permission-Based Access Control (PBAC).
- [`IdentityDbContext`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/IdentityDbContext.cs): Isolated from the main application database for clean security boundary separation.
- [`TokenService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Services/TokenService.cs): Handles secure JWT Access Token generation, permission claim enrichment, and Refresh Token rotation.
- [`JwtSecretValidator`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Security/JwtSecretValidator.cs): Enforces cryptographic secret length (`>= 32` bytes) and blocks placeholder secrets outside `Development` at startup.
- [`IdentityDatabaseSeeder`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Services/IdentityDatabaseSeeder.cs): Environment-aware seeder that restricts demo users to `Development` and supports `Seed:Admin:*` provisioning in `Production`.
- **PBAC Engine:** [`PermissionPolicyProvider`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Security/PermissionPolicyProvider.cs), [`PermissionAuthorizationHandler`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Security/PermissionAuthorizationHandler.cs), and [`PermissionService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Services/PermissionService.cs) with in-memory caching.

### E. Infrastructure: [`CleanArchitecture.Infrastructure.Shared`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared)
General infrastructure services and cross-cutting components:
- [`DbAppSettingsService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/DbAppSettingsService.cs): Manages runtime configuration with graceful fallback to `IConfiguration`.
- [`NotificationService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/NotificationService.cs): Persists and manages user notification read states.
- [`IdempotencyService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/IdempotencyService.cs): Caches execution results to prevent duplicate transaction submissions.
- [`SmtpEmailService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/SmtpEmailService.cs): Standard SMTP email delivery service.
- [`QueuedHostedService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/QueuedHostedService.cs) & **Hangfire:** Handles persistent background tasks and scheduled recurring jobs.

### F. Infrastructure: [`CleanArchitecture.Infrastructure.Messaging`](../src/Infrastructure/CleanArchitecture.Infrastructure.Messaging)
Asynchronous message bus integration backed by **MassTransit**:
- Default transport: **InMemory** (zero setup required for local development and integration tests).
- Production transports switchable via `appsettings.json`: **RabbitMQ** or **ActiveMQ**.
- [`MassTransitEventBus`](../src/Infrastructure/CleanArchitecture.Infrastructure.Messaging/MassTransitEventBus.cs) implements `IEventBus`.
- Consumers (such as `ProductCreatedConsumer`) react to domain events asynchronously.

### G. Presentation: [`CleanArchitecture.WebAPI`](../src/Presentation/CleanArchitecture.WebAPI)
RESTful API gateway for external consumers and the Blazor WebUI:
- **Controllers:** `AuthController`, `ProductsController`, `UsersController`, `AuditLogsController`, `AppSettingsController`, `NotificationsController`, `JobsController`.
- **API Versioning:** Powered by `Asp.Versioning` (URL segments `/api/v1/...` and `X-Api-Version` headers).
- **Scalar UI Offline:** Modern interactive API documentation at `/scalar/v1`, bundled locally via `/js/scalar.min.js` (100% offline and air-gapped capable).
- **Observability:** Complete OpenTelemetry integration (Logs, Traces, Metrics) streaming to OTLP collectors (with opt-in console exporter via `OpenTelemetry:EnableConsoleExporter`) plus a clickable CLI Startup URL Banner on `ApplicationStarted`.
- **Security & Resilience:** Per-client IP partitioned ASP.NET Core Rate Limiting (with `ForwardedHeaders` reverse proxy support), ASP.NET Identity Account Lockout, HSTS, Output Caching, and sanitized Global Exception Handling Middleware with `traceId` correlation.

### H. Presentation: [`CleanArchitecture.WebUI`](../src/Presentation/CleanArchitecture.WebUI)
Interactive enterprise frontend built with **Blazor Server** (.NET 10) and **MudBlazor Material Design**:
- Executive Dashboard with real-time KPI metrics (`Home.razor`).
- Dynamic Role-Permission Matrix for PBAC administration (`Users.razor`).
- Interactive Audit Trail with side-by-side JSON diff viewer (`AuditLogs.razor`).
- Runtime App Settings & Feature Flags management panel (`AppSettings.razor`).
- Reactive Topbar Notification Panel with optimistic badge counts (`NotificationPanel.razor`).
- Spotlight Command Palette (`CommandPalette.razor` via `Ctrl + K` / `Cmd + K`).
- Reusable Shared Component Library (`PageHeader`, `EmptyState`, `ConfirmDeleteDialog`, `TableSkeleton`, `StatCard`).
- Secure client architecture: [`ApiAuthenticationStateProvider`](../src/Presentation/CleanArchitecture.WebUI/Services/ApiAuthenticationStateProvider.cs), [`TokenProvider`](../src/Presentation/CleanArchitecture.WebUI/Services/TokenProvider.cs), silent token refresh, and typed HTTP clients.

---

## 4. Key Design Patterns & Cross-Cutting Concerns

### A. CQRS & Mediator Pipeline Behaviours
Request execution follows the exact registration order in [`Application/DependencyInjection.cs`](../src/Core/CleanArchitecture.Application/DependencyInjection.cs):
```mermaid
sequenceDiagram
    participant C as Controller / Client
    participant M as Mediator Pipeline
    participant I as IdempotencyBehaviour
    participant L as LoggingBehaviour
    participant V as ValidationBehaviour
    participant H as RequestHandler
    participant D as DomainEventPublishingBehaviour
    participant DB as UnitOfWork / ApplicationDbContext

    C->>M: Send(Command / Query)
    M->>I: Check Idempotency-Key (POST/PUT/PATCH/DELETE)
    alt Idempotency Hit (Scoped per User + RequestType)
        alt SHA-256 Payload Mismatch
            I-->>C: Throw IdempotencyConflictException (HTTP 422)
        else Matching Payload
            I-->>C: Return Cached Response (Short-circuit)
        end
    else Idempotency Miss / No Header (In-Flight Key Lock Acquired)
        I->>L: Log Request Name & Execution Timer
        L->>V: FluentValidation Check
        alt Validation Failed
            V-->>C: Throw ValidationException (HTTP 400 + traceId)
        else Validation Passed
            V->>H: Execute Use Case Logic
            H->>DB: SaveChangesAsync() (Queues Committed Domain Events)
            H-->>D: Return Result<T>
            D->>DB: GetAndClearDomainEvents() (Drains Post-Commit Queue)
            D->>D: Publish Committed Events to IEventBus (MassTransit)
            D-->>C: Return Result<T>
        end
    end
```

### B. Audit Trail & Mutation Diffing Interceptor
Every entity state modification in [`ApplicationDbContext`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/ApplicationDbContext.cs) is monitored by [`AuditableEntityInterceptor`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/Interceptors/AuditableEntityInterceptor.cs):
1. **Pre-Save Phase:** Automatically populates `CreatedAt`, `CreatedBy`, `ModifiedAt`, and `ModifiedBy` based on the active user context (`ICurrentUserService`).
2. **Mutation Auditing:** Extracts snapshots of before (`OldValues`) and after (`NewValues`) in JSON format, detects modified properties, and writes records into the `AuditLogs` table within the same database transaction.

### C. Permission-Based Access Control (PBAC) Engine
Rather than coupling authorization to hardcoded role strings (`[Authorize(Roles = "Admin")]`), the application uses granular permissions:
- Usage: `[HasPermission(Permissions.Products.Create)]`
- `PermissionPolicyProvider` detects permission policy prefixes and dynamically registers authorization policies.
- `PermissionAuthorizationHandler` evaluates whether the user's JWT contains the required permission claim or if the user's assigned role has the permission mapped.
- `PermissionService` caches role-permission mappings using `IMemoryCache` (15-minute TTL) with automatic cache invalidation upon updates.

### D. Dynamic Runtime App Settings & Feature Flags
- System settings are stored in the `AppSettings` database table.
- Settings can be modified at runtime via the WebUI without requiring application restarts or redeployments.
- [`DbAppSettingsService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/DbAppSettingsService.cs) queries in-memory cache first, falling back to database entries and gracefully defaulting to `appsettings.json` file settings.

### E. Idempotency & Double-Submit Protection
For mutating HTTP operations (`POST`, `PUT`, `PATCH`, `DELETE`):
- Clients send the HTTP header `Idempotency-Key: <unique-guid>` (read by [`HttpIdempotencyKeyAccessor`](../src/Presentation/CleanArchitecture.WebAPI/Services/HttpIdempotencyKeyAccessor.cs); ignored on `GET`/`HEAD`).
- [`IdempotencyBehaviour`](../src/Core/CleanArchitecture.Application/Common/Behaviours/IdempotencyBehaviour.cs) scopes every cache entry as `{userId|anon}:{RequestType.FullName}:{key}` to prevent cross-user response leaks and cross-command collisions.
- [`IdempotencyService`](../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/IdempotencyService.cs) acquires a reference-counted per-key `SemaphoreSlim` in-flight lock so concurrent duplicate requests wait for the first execution and receive its cached response instead of racing.
- A SHA-256 hash of the serialized request payload is stored alongside the cached response; reusing an `Idempotency-Key` with a modified payload throws [`IdempotencyConflictException`](../src/Core/CleanArchitecture.Application/Common/Exceptions/IdempotencyConflictException.cs) (`422 Unprocessable Entity`).

### F. In-App Notification Framework
- Uses [`INotificationService`](../src/Core/CleanArchitecture.Application/Common/Interfaces/INotificationService.cs) to dispatch alerts.
- Supports targeted personal notifications (`TargetUserId`) and system-wide broadcast alerts (`TargetUserId == null`).
- Integrates with MassTransit consumers and background workers for asynchronous dispatch.

### G. ADR: CQRS Data Access Convention (`IUnitOfWork` vs `IApplicationDbContext`)
Both `IUnitOfWork` and `IApplicationDbContext` resolve to the **same Scoped `ApplicationDbContext` instance** per request, but their roles are strictly separated along CQRS boundaries and enforced automatically by `DataAccessConventionTests`:

| Rule | Convention | Rationale |
|---|---|---|
| **R1 — Commands (`*.Commands.*`)** | Inject **`IUnitOfWork`** (`+ IRepository<T>`). Never inject `IApplicationDbContext`. | Keeps state mutations encapsulated inside Domain aggregates and easy to unit-test with mocked repositories. |
| **R2 — Queries (`*.Queries.*`)** | Inject **`IApplicationDbContext`** (read-only). Never inject `IUnitOfWork` or `IRepository<T>`. Always use `AsNoTracking()` + DTO projection. | Enables full EF Core LINQ query composition, filtering, pagination, and zero-overhead SQL projection without loading full aggregates. |
| **R3 — Single Commit Boundary** | `SaveChangesAsync` exists **only** on `IUnitOfWork` (removed from `IApplicationDbContext`). | Guarantees one clear transactional entry point for all state mutations. |
| **R4 — Post-Commit Domain Events** | `ApplicationDbContext.SaveChangesAsync` queues domain events **only after** `base.SaveChangesAsync` succeeds; `IUnitOfWork.GetAndClearDomainEvents()` drains that committed queue. | Structurally prevents uncommitted/"ghost" domain events from being published if a database save fails. |
| **R5 — Infrastructure Lifecycle** | `IUnitOfWork` does **not** implement `IDisposable`; Infrastructure services that persist changes save via `IUnitOfWork`. | Prevents premature disposal of the DI-owned Scoped `ApplicationDbContext`. |

### H. Production Security & Runtime Hardening (v1.10.0)
Version `1.10.0` introduces defense-in-depth defaults so newly scaffolded projects do not ship insecure development conveniences to production:

1. **Startup JWT Secret Enforcement ([`JwtSecretValidator`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Security/JwtSecretValidator.cs)):** Fails fast during startup if `Jwt:Secret` is missing, shorter than 32 UTF-8 bytes (256 bits), or matches the development placeholder outside `Development`.
2. **Environment-Aware Identity Seeding ([`IdentityDatabaseSeeder`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/Services/IdentityDatabaseSeeder.cs)):** Demo accounts (`admin@localhost`, `member@localhost`) are seeded exclusively in `Development`. Production seeds roles & permissions and optionally provisions an initial administrator from `Seed:Admin:Email` + `Seed:Admin:Password`.
3. **Per-Client IP Rate Limiting & Account Lockout:** Both `auth` (10 req/min) and `fixed` (100 req/min) policies partition buckets by client IP (`RemoteIpAddress` resolved through `UseForwardedHeaders()`), preventing a single attacker from exhausting a global quota. `AuthController.Login` enables ASP.NET Identity lockout (`5` failed attempts -> `15m` lockout).
4. **Least-Privilege Hangfire ([`HangfireSetupExtensions`](../src/Presentation/CleanArchitecture.WebAPI/Infrastructure/HangfireSetupExtensions.cs)):** Auto-creation of `CleanArchitectureHangfireDb` uses parameterized SQL (`DB_ID(@dbName)` + `QUOTENAME`) and defaults to `false` outside `Development` (`Hangfire:AutoCreateDatabase`), while `/hangfire` dashboard exposure is gated by `Hangfire:Dashboard:Enabled` (default `false` outside `Development`) and `LocalRequestsOnlyAuthorizationFilter`. [`JobsController`](../src/Presentation/CleanArchitecture.WebAPI/Controllers/JobsController.cs) enforces PBAC via `[HasPermission(Permissions.Jobs.Manage)]`.
5. **Sanitized Exception Responses ([`ExceptionHandlingMiddleware`](../src/Presentation/CleanArchitecture.WebAPI/Middleware/ExceptionHandlingMiddleware.cs)):** Unhandled exceptions are never swallowed by CQRS handlers; the middleware logs the full stack trace with `TraceIdentifier`, returns `traceId` to the client, and suppresses `details` (`exception.Message`) outside `Development`.
6. **Self-Registration Toggle & HSTS:** Public user registration can be disabled in internal deployments via `Registration:Enabled = false` (`403 Forbidden`), and `UseHsts()` is enabled in non-Development environments.

---

## 5. Database Strategy & Multi-DbContext Architecture

The solution cleanly decouples application domain data from security and background storage:

| DbContext | Default Physical Database | Responsibility & Entities |
|---|---|---|
| [`ApplicationDbContext`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/ApplicationDbContext.cs) | `CleanArchitectureDb` | Stores core business entities (`Products`, `AuditLogs`, `AppSettings`, `Notifications`). Maintained via Persistence layer EF Core migrations. |
| [`IdentityDbContext`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/IdentityDbContext.cs) | `CleanArchitectureIdentityDb` | Stores ASP.NET Core Identity tables (`AspNetUsers`, `AspNetRoles`, `RoleClaims`, `RolePermissions`, `RefreshTokens`). Maintained via Identity layer migrations. |
| **Hangfire Storage** | `CleanArchitectureHangfireDb` | Stores scheduler states and persistent background jobs (`Hangfire.SqlServer`, `Hangfire.PostgreSql`, or `Hangfire.InMemory` for SQLite). Auto-created in `Development` (`Hangfire:AutoCreateDatabase = true`); pre-provisioned with least-privilege credentials in `Production`. |

> [!NOTE]
> Separating Identity and Application databases simplifies enterprise security compliance (e.g. isolating sensitive credential databases from transaction databases across physical servers).

### Multi-Provider Support & Migration Lifecycle (`Database:AutoMigrate`)

1. **Supported Providers (`--database`):**
   - `sqlserver` *(default)*: `Microsoft.EntityFrameworkCore.SqlServer` + pre-generated initial migrations in `Persistence/Migrations` and `Identity/Migrations`.
   - `postgresql`: `Npgsql.EntityFrameworkCore.PostgreSQL` (SQL Server migrations are excluded at scaffold time so native PostgreSQL migrations can be generated cleanly).
   - `sqlite`: `Microsoft.EntityFrameworkCore.Sqlite` (local file database, zero external server setup).
2. **Design-Time DbContext Factories:**
   - [`ApplicationDbContextFactory`](../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/ApplicationDbContextFactory.cs) and [`IdentityDbContextFactory`](../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/IdentityDbContextFactory.cs) implement `IDesignTimeDbContextFactory<TContext>`, resolving `WebAPI/appsettings*.json` automatically so `dotnet ef` and Visual Studio Package Manager Console (`Add-Migration` / `Update-Database`) work reliably across Windows, Linux, and macOS without booting the full Kestrel host.
3. **Startup Migration Gating (`Database:AutoMigrate`):**
   - **`Development` (`appsettings.Development.json` -> `Database:AutoMigrate = true`):** On startup (prior to `IdentityDatabaseSeeder.SeedAsync()`), `WebAPI` checks `Database.GetMigrations().Any()` for **both** `ApplicationDbContext` and `IdentityDbContext`. If migrations exist, it executes `MigrateAsync()`; otherwise (e.g., fresh `postgresql`, `sqlite`, or `--include-sample false` project before initial migration generation), it falls back to `EnsureCreatedAsync()`.
   - **`Production` (`appsettings.json` -> `Database:AutoMigrate = false`):** Disabled by default to enforce least-privilege database runtime accounts (migrations should be applied in CI/CD release pipelines via `dotnet ef database update` or EF Core migration bundles for both `ApplicationDbContext` and `IdentityDbContext`).

---

## 6. Observability, CLI Startup Banner & API Documentation

- **Distributed Tracing & Metrics (OpenTelemetry):**
  Configured in `Program.cs` for both WebAPI and WebUI. Instruments ASP.NET Core and HttpClient, streaming telemetry via gRPC OTLP when `OpenTelemetry:OtlpEndpoint` is configured. Verbose raw console metric/log dumps are opt-in via `OpenTelemetry:EnableConsoleExporter = true` (`false` by default) so terminal logs remain clean during local development.
- **Clickable CLI Startup URL Banner:**
  Both WebAPI and WebUI hook `app.Lifetime.ApplicationStarted` to print a clean summary of active Kestrel listening URLs (`Scalar`, `Hangfire`, `Health`, and `WebUI`) at the bottom of the terminal once startup completes.
- **Offline Scalar UI:**
  A modern OpenAPI documentation interface at `/scalar/v1`. The JavaScript bundle [`scalar.min.js`](../src/Presentation/CleanArchitecture.WebAPI/wwwroot/js/scalar.min.js) is served locally from WebAPI `wwwroot`, ensuring complete functionality in air-gapped or restricted intranet enterprise networks.

---

## 7. Testing Strategy

The solution includes a 4-layer automated test suite (**105 tests total**) utilizing **xUnit v3**, **Shouldly**, and **Moq**, executed on every push/PR in [`.github/workflows/ci.yml`](../.github/workflows/ci.yml):

1. **Domain Unit Tests ([`CleanArchitecture.Domain.UnitTests`](../tests/CleanArchitecture.Domain.UnitTests) — 12 tests):** Tests `Product`, `AppSetting`, and `Notification` entity invariants, state transitions, and domain event emission.
2. **Application Unit Tests ([`CleanArchitecture.Application.UnitTests`](../tests/CleanArchitecture.Application.UnitTests) — 33 tests):** Tests FluentValidation rules, pipeline behaviours (`IdempotencyBehaviour`, `DomainEventPublishingBehaviour`), `Permissions`, and CQRS command handlers with mocked `IUnitOfWork` / `IRepository<T>`.
3. **Architecture Convention Tests ([`DataAccessConventionTests.cs`](../tests/CleanArchitecture.Application.UnitTests/Architecture/DataAccessConventionTests.cs) — 4 tests):** Reflection-based guardrails enforcing Rules R1–R3 and REL-03 across all CQRS handlers and interfaces.
4. **End-to-End Integration & Security Tests ([`CleanArchitecture.Application.IntegrationTests`](../tests/CleanArchitecture.Application.IntegrationTests) — 56 tests):**
   - Utilizes `Microsoft.AspNetCore.Mvc.Testing.WebApplicationFactory` with **SQLite In-Memory** (zero external SQL Server required).
   - Verifies full HTTP pipelines, PBAC authorization, audit diffing, environment-aware seeding, startup JWT secret validation, sanitized 500 responses, per-IP rate limiting, account lockout, `Registration:Enabled` gating, and concurrent idempotency locking.

---

## 8. Package Governance & Container Hardening

- **Central Package Management ([`Directory.Packages.props`](../Directory.Packages.props)):** All NuGet versions and transitive security overrides (`CentralPackageTransitivePinningEnabled = true`) are managed in one root file, eliminating version drift across `.csproj` files.
- **Automated Dependency Auditing:** GitHub Actions CI fails the build if `dotnet list CleanArchitecture.sln package --vulnerable --include-transitive` reports any vulnerable package, complemented by weekly [`.github/dependabot.yml`](../.github/dependabot.yml) updates.
- **Multi-Stage Non-Root Container ([`Dockerfile`](../Dockerfile)):** Copies `Directory.Build.props`, `Directory.Packages.props`, and `nuget.config` prior to `dotnet restore` for optimal layer caching and runs the final container as non-root `USER $APP_UID`. Secrets for [`docker-compose.yml`](../docker-compose.yml) are externalized via [`.env.example`](../.env.example).

---

## 9. NuGet Template Distribution & Modular Parameters

This repository packages directly as a reusable `dotnet new` template (`Minimdev.CleanArchitecture.Template`):
- Configured in [`Minimdev.CleanArchitecture.Template.csproj`](../Minimdev.CleanArchitecture.Template.csproj), [`.template.config/template.json`](../.template.config/template.json), [`.template.config/ide.host.json`](../.template.config/ide.host.json), and [`.template.config/dotnetcli.host.json`](../.template.config/dotnetcli.host.json).
- Supports modular project generation via `--database` (`sqlserver` | `postgresql` | `sqlite`), `--use-webui`, `--include-sample`, `--use-messaging` (with `NullEventBus` fallback in `Infrastructure.Shared`), `--use-hangfire`, `--use-otel`, `--include-docker`, and `--include-tests`.
- Template-only `<DefineConstants>` in [`Directory.Build.props`](../Directory.Build.props) (`<!--#if (false)-->`) enables building and running all 106 tests directly on the template repository while stripping all `#if` preprocessor directives cleanly when users instantiate a project.
- Automated publishing script provided at [`publish.ps1`](../publish.ps1), with workflow instructions documented in [`docs/RELEASE_PROCESS.md`](RELEASE_PROCESS.md).
