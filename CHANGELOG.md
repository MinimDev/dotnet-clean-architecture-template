# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [1.11.1] - 2026-12-30

### Fixed
- **OpenAPI 3.0 HTTP Bearer Authentication**: Switched `ConfigureSwaggerOptions` JWT security scheme from legacy `SecuritySchemeType.ApiKey` to `SecuritySchemeType.Http` (`Scheme = "bearer"`, `BearerFormat = "JWT"`). Scalar UI, Swagger UI, and Postman imports now automatically prepend `Bearer ` so users only need to paste the raw `accessToken` (`653d7b1`).
- **Explicit `IdentityDbContext` Migrations Assembly**: Configured `MigrationsAssembly(typeof(IdentityDbContext).Assembly.FullName)` explicitly in `Infrastructure.Identity/DependencyInjection.cs` across SQL Server, PostgreSQL, and SQLite, matching `Infrastructure.Persistence`.

### Changed
- **Offline Scalar UI Upgrade**: Updated the bundled self-hosted `@scalar/api-reference` asset (`wwwroot/js/scalar.min.js`) from `1.53.1` to **`1.89.0`** (100% offline capable, no CDN dependency).
- **Explicit Migration Workflow (Zero Implicit Startup DDL)**: Removed implicit `EnsureCreatedAsync()` / auto-migration on startup in `WebAPI/Program.cs` so schema changes remain 100% deterministic under EF Core migrations (`InitApplicationDbContext` & `InitIdentity` → `database update` / `Update-Database` for both `ApplicationDbContext` and `IdentityDbContext`) (`2468882`).

### Documentation
- Added step-by-step multi-`DbContext` migration initialization (`InitApplicationDbContext` & `InitIdentity`) and `database update` / `Update-Database` instructions for both `.NET CLI` and Visual Studio Package Manager Console in `README.md`, `docs/ARCHITECTURE.md`, and ArchStudio `User_Guide.md`.

## [1.11.0] - 2026-12-29

### Added
- **Modular `dotnet new` & IDE Wizard Parameters**: Added 8 interactive template parameters across `.template.config/template.json`, `ide.host.json` (Visual Studio & Rider checkboxes/dropdown), and `dotnetcli.host.json` (short CLI flags):
  - `--database` (`-db`): Choose between **`sqlserver`** (default), **`postgresql`** (`Npgsql.EntityFrameworkCore.PostgreSQL` + `Hangfire.PostgreSql` + `postgres:17-alpine` Docker Compose), and **`sqlite`** (`Microsoft.EntityFrameworkCore.Sqlite` + `Hangfire.InMemory` zero-config local DB).
  - `--use-webui` (`-ui`): Toggle the Blazor Server + MudBlazor frontend (`CleanArchitecture.WebUI`) for pure REST API / microservice backends.
  - `--include-sample` (`-s`): Toggle the sample `Product` CRUD feature across Domain, Application, Persistence, Messaging, WebAPI, WebUI, and Tests for clean blank-slate projects.
  - `--use-messaging` (`-msg`): Toggle `CleanArchitecture.Infrastructure.Messaging` (MassTransit), automatically falling back to a new in-process `NullEventBus` when disabled.
  - `--use-hangfire` (`-hf`): Toggle Hangfire background job infrastructure, dashboard, `JobsController`, and `Permissions.Jobs`.
  - `--use-otel` (`-otel`): Toggle OpenTelemetry tracing, metrics, and OTLP logging instrumentation across `WebAPI` and `WebUI`.
  - `--include-docker` (`-dk`): Toggle `Dockerfile`, `docker-compose.yml`, `.dockerignore`, and `.env.example`.
  - `--include-tests` (`-t`): Toggle Domain Unit, Application Unit, and Integration Test projects.

### Changed
- **Dependency & License Safeguards**: Aligned `MassTransit`, `MassTransit.RabbitMQ`, and `MassTransit.ActiveMQ` on `8.5.13` (`Apache-2.0` Open Source), pinned `Newtonsoft.Json 13.0.4` in transitive security pins, and added Dependabot major-version guards to prevent unintended commercial (`MassTransit v9`) or `.NET 11` upgrades.

### Fixed
- **Dockerfile Publish Stage Reference**: Fixed `COPY --from=build /app/publish .` stage alias in `Dockerfile`.
- **Messaging-Hangfire Decoupling**: Removed unused `Hangfire.Core` reference from `CleanArchitecture.Infrastructure.Messaging` and `ProductCreatedConsumer`.

## [1.10.0] - 2026-12-28

### Security
- **Environment-Aware Identity Seeding (`SEC-01`)**: Extracted `IdentityDatabaseSeeder` so demo users (`admin@localhost`, `member@localhost`) are seeded exclusively in `Development`. Production/Staging environments seed roles & permissions only, plus an optional initial admin via `Seed:Admin:Email` and `Seed:Admin:Password`.
- **Startup JWT Secret Validation (`SEC-02`)**: Added `JwtSecretValidator` rejecting empty, `< 32`-byte, or placeholder secrets outside `Development`. Moved development secret out of `appsettings.json` into `appsettings.Development.json` and `.env.example`.
- **Scoped Idempotency, Payload Fingerprinting & In-Flight Locking (`SEC-03`)**: Scoped idempotency cache keys by `{userId|anon}:{RequestType}:{key}`, restricted `HttpIdempotencyKeyAccessor` to mutating HTTP methods (`POST/PUT/PATCH/DELETE`), verified SHA-256 request payload hashes (returning `422 Unprocessable Entity` on mismatch), and added reference-counted per-key `SemaphoreSlim` locks to prevent parallel race conditions.
- **Per-Client IP Rate Limiting & Account Lockout (`SEC-04`)**: Partitioned `auth` and `fixed` rate limiters per client IP (with `UseForwardedHeaders()` reverse proxy support) to prevent single-attacker global login DoS, and enabled ASP.NET Identity account lockout (`MaxFailedAccessAttempts = 5`).
- **Error Response Sanitization (`SEC-05`)**: `ExceptionHandlingMiddleware` now omits `Details` (`exception.Message`) outside `Development`, includes `traceId` correlation, and handlers no longer catch generic `Exception` to leak internal SQL/infrastructure messages.
- **Hangfire Least-Privilege & PBAC (`SEC-06`, `SEC-07`, `SEC-11`)**: Parameterized Hangfire DB creation SQL (`DB_ID(@dbName)` + `QUOTENAME`), gated `Hangfire:AutoCreateDatabase` and `Hangfire:Dashboard:Enabled` to `Development` by default, and migrated `JobsController` from `[Authorize(Roles = "Admin")]` to `[HasPermission(Permissions.Jobs.Manage)]`.
- **Zero Vulnerable Dependencies (`SEC-08`)**: Replaced legacy `Microsoft.AspNetCore.Http 2.3.x` with `<FrameworkReference Include="Microsoft.AspNetCore.App" />`, upgraded EF Core & ASP.NET Core packages to `10.0.16`, and added CI vulnerability auditing (`--vulnerable --include-transitive`).
- **Runtime & Container Hardening (`SEC-09`, `SEC-10`, `SEC-11`)**: Added `Registration:Enabled` toggle for public self-registration, `UseHsts()` in non-Development WebAPI, non-root `USER $APP_UID` in `Dockerfile`, and `.env`-driven `docker-compose.yml`.

### Changed
- **BREAKING — Strict CQRS Data Access Convention**:
  - Removed `SaveChangesAsync` from `IApplicationDbContext` (`IApplicationDbContext` is now strictly read-only for `*.Queries.*` handlers).
  - Migrated all state-mutating command handlers (`UpdateAppSetting`, `MarkNotificationAsRead`, `MarkAllNotificationsAsRead`) and write paths in `NotificationService` / `DbAppSettingsService` to `IUnitOfWork` + `IRepository<T>`.
  - Removed `IDisposable` from `IUnitOfWork` (`REL-03`) so `UnitOfWork` never prematurely disposes the DI-owned Scoped `ApplicationDbContext`.
- **Central Package Management (CPM)**: Consolidated all NuGet package versions and transitive security pins into `Directory.Packages.props` (`ManagePackageVersionsCentrally` + `CentralPackageTransitivePinningEnabled`) and added `.github/dependabot.yml`.
- **Pure Zero-Package Domain Layer**: Decoupled `IDomainEvent` from `Mediator.Abstractions`, leaving `CleanArchitecture.Domain` with zero NuGet package references and eliminating `MSG0005` compiler warnings.
- **OpenTelemetry Console Exporters**: Restricted verbose OpenTelemetry `AddConsoleExporter()` for metrics and log records to `Development`.

### Fixed
- **Post-Commit Domain Event Queueing (`REL-01`)**: `ApplicationDbContext.SaveChangesAsync` now collects domain events into an internal committed queue *only after* `base.SaveChangesAsync` succeeds, structurally preventing uncommitted/"ghost" domain events from publishing on failed saves.
- **Dockerfile Multi-Stage Restore (`REL-02`)**: Copy `Directory.Build.props`, `Directory.Packages.props`, and `nuget.config` prior to `dotnet restore` in `Dockerfile`.
- **Startup Failure Exit Code (`REL-04`)**: Rethrow unhandled startup exceptions in `WebAPI/Program.cs` so container orchestrators observe a non-zero exit code.

### Added
- **Expanded Automated Test Suite (105 Tests)**: Added `Domain.UnitTests` entity invariant tests, reflection-based `DataAccessConventionTests` architecture tests, startup security & middleware tests, per-IP rate limiting, lockout, and concurrent idempotency integration tests, all executed automatically in GitHub Actions CI.
- **Clickable CLI Startup URL Banner (`DX`)**: Both `WebAPI` and `WebUI` now print a clean, clickable URL summary (`Scalar`, `Hangfire`, `Health`, `WebUI`) on `ApplicationStarted`, with raw OpenTelemetry console metric/log dumps moved behind opt-in `OpenTelemetry:EnableConsoleExporter` (`false` by default) so terminal ports never scroll out of view.

## [1.9.1] - 2026-11-24

### Changed
- **NuGet & GitHub README Presentation Polish**:
  - Replaced raw HTML footer with pure Markdown to ensure clean rendering on NuGet.org without unescaped tags.
  - Replaced unsupported `<details>` and Mermaid diagrams with clean Markdown callout linking directly to interactive GitHub diagrams.
  - Converted shields.io badges to compact `style=flat-square` (20px) and fixed relative links (`LICENSE`, `tests`, `docs`) to absolute GitHub URLs to avoid 404s on NuGet.org.
- **Dependency & Package Updates**:
  - Updated MudBlazor to `9.14.0`.
  - Updated OpenTelemetry instrumentation & exporters to `1.21.0`.
  - Updated Microsoft.Data.SqlClient to `7.1.2`.
  - Updated FluentValidation & DI extensions to `12.2.0`.
  - Updated Hangfire (Core, AspNetCore, SqlServer) to `1.8.25`.
  - Updated Mapster & DI to `10.0.14`.
  - Unified Microsoft Entity Framework Core & ASP.NET Core packages to `10.0.11`.
  - Updated test runner SDK (`Microsoft.NET.Test.Sdk` to `18.12.0`, `coverlet.collector` to `10.1.1`, `Moq` to `4.21.0`).
- **Security**:
  - Patched `System.Security.Cryptography.Xml` to `10.0.15` to resolve security advisories (GHSA-r955-8q5j-3h83, GHSA-7hqp-7c5m-4vq6, GHSA-c399-9853-6jmj).
  - Patched `Microsoft.AspNetCore.Http` to `2.3.14`.

## [1.9.0] - 2026-10-30

### Added
- **Source-Generated Mediator Migration (100% Free MIT License)**:
  - Replaced commercial/dual-licensed MediatR with compile-time **martinothamar/Mediator** (Mediator.Abstractions & Mediator.SourceGenerator), removing all licensing friction and commercial fees.
  - Eliminated runtime reflection overhead with Roslyn Source Generators generating strongly-typed in-process dispatchers at build-time.
  - Converted CQRS handlers and pipeline behaviors to ValueTask<TResult> to achieve zero-allocation on synchronous paths and minimize GC churn.
  - Full compatibility with **.NET 10 Native AOT** compilation for lightning-fast container startup.
  - Configured compile-time [assembly: MediatorOptions(ServiceLifetime = ServiceLifetime.Scoped)] to perfectly integrate with Entity Framework Core scoped DbContexts without captive dependencies.
  - Purified CleanArchitecture.Domain layer to **zero external package dependencies** with a decoupled, framework-agnostic IDomainEvent interface.
  - Retained 100% compatibility across all custom pipeline behaviors (IdempotencyBehaviour, LoggingBehaviour, ValidationBehaviour, and DomainEventPublishingBehaviour).
## [1.8.0] - 2026-10-23

### Added
- **Centralized Reactive Notification State** — Instant, zero-delay notification state updates across the frontend:
  - `NotificationStateService` scoped service providing centralized unread count state, list storage, and `OnChange` event dispatching for instant Blazor UI reactivity.
  - Silent token refresh fallback on `401 Unauthorized` in `AuthorizedHttpClient` to prevent UI lockouts and automatically maintain authentication sessions.
  - Event-driven badge updates in `MainLayout.razor` via `NavigationManager.LocationChanged` and reduced fallback polling interval.
  - Animated badge pulse/bounce indicators (`@key="_unreadCount"`) when new notifications arrive.
- **Enterprise Application Shell & Navigation Modernization**:
  - Spotlight-style global Command Palette (`CommandPalette.razor`) triggered via `Ctrl + K` or `Cmd + K`, featuring keyboard-navigable search across menus, modules, external docs (Scalar, Hangfire), and quick actions.
  - Dynamic route hierarchy breadcrumbs bar (`AppBreadcrumbs.razor`) seamlessly integrated above page content.
  - Theme Preset Engine (`ThemePickerMenu.razor`) offering 6 curated enterprise themes: Cobalt Blue, Emerald Green, Indigo Night, Deep Purple, Amber Sunset, and Crimson Red.
  - Standalone dedicated `AuthLayout.razor` for authentication workflows with sleek slate/cobalt dark mode styling (eliminated magenta AI glow).
- **Shared Reusable Component Library (`CleanArchitecture.WebUI.Components.Shared`)**:
  - `PageHeader.razor` — standardized enterprise header component with title, subtitle, icon box, chips/badges, and responsive action button slots.
  - `EmptyState.razor` — friendly empty state container with thematic iconography, descriptive guidance, and primary call-to-action buttons.
  - `ConfirmDeleteDialog.razor` — enterprise modal confirmation for destructive operations with double-click protection, loading spinner, and target item highlight.
  - `TableSkeleton.razor` — wave animation placeholder for data tables and grids.
  - `StatCard.razor` — standardized metric/KPI summary card with icon containers, trend badges, and hover lift physics.
- **Enterprise CRUD Pages Polish**:
  - `Products.razor`: View Switcher with Grid Cards and Data Table views, integrated `PageHeader`, `EmptyState`, and `ConfirmDeleteDialog`.
  - `Users.razor`: Modernized PBAC permission matrix with live search filtering, unsaved changes dirty state badge, `TableSkeleton`, and 100% English copywriting.
  - `AuditLogs.razor`: Side-by-side JSON diff viewer, action filter chips, user search, `PageHeader`, and `TableSkeleton`.
  - `AppSettings.razor`: Group category chips, dirty state indicators per field, `PageHeader`, and `EmptyState`.
- **Design System & Micro-Interactions**:
  - CSS keyframe animations for dialog entrance zoom (`dialogEntrance`).
  - Smooth table row hover transitions.
  - Mobile touch target accessibility (>= 32-44px) and smartphone modal viewport adjustments (`max-width: calc(100vw - 24px)`).

## [1.7.0] - 2026-10-20

### Added
- **Permission-Based Access Control (PBAC)** — Enterprise granular security model replacing static role strings with dynamic, permission-based policies:
  - Granular permission constants defined in `CleanArchitecture.Application.Common.Security.Permissions` across functional modules (`Products`, `Users`, `AuditLogs`, `AppSettings`, `Notifications`), complete with `GetAll()` and `GetGrouped()` reflection-free helper methods.
  - Declarative `[HasPermission(...)]` authorization attribute in Application layer allowing seamless decoration on API controllers and endpoints.
  - Dynamic authorization policy provider `PermissionPolicyProvider` implementing `IAuthorizationPolicyProvider` to dynamically synthesize authorization policies on-demand without tedious manual policy configuration in `Program.cs`.
  - `PermissionAuthorizationHandler` implementing `AuthorizationHandler<PermissionRequirement>` with automatic superadmin bypass (users in role `"Admin"` inherently possess all permissions).
  - Role-Permission database mapping via `RolePermission` entity in `CleanArchitecture.Infrastructure.Identity.Models` with unique compound indexing on `(RoleName, Permission)`.
  - `IPermissionService` contract and `PermissionService` implementation in Identity layer backed by in-memory caching (`IMemoryCache`) with automatic cache invalidation on permission updates.
  - Claims-based JWT enrichment: `TokenService` appends permission claims (`"permission"`) to JWT access tokens during login and refresh operations, eliminating redundant database roundtrips during HTTP request processing.
  - PBAC API management endpoints in `UsersController`:
    - `GET /api/v1/Users/permissions` — retrieves all system permissions grouped by module.
    - `GET /api/v1/Users/roles/{roleName}/permissions` — retrieves active permissions for a role.
    - `PUT /api/v1/Users/roles/{roleName}/permissions` — updates permissions assigned to a role.
  - WebAPI endpoint guard modernization:
    - `ProductsController`: guarded with `[HasPermission(Permissions.Products.*)]`.
    - `UsersController`: guarded with `[HasPermission(Permissions.Users.*)]`.
    - `AuditLogsController`: guarded with `[HasPermission(Permissions.AuditLogs.View)]`.
    - `AppSettingsController`: guarded with `[HasPermission(Permissions.AppSettings.*)]`.
  - Interactive WebUI Role & Permission Management (`Users.razor`):
    - Tabbed interface separating "Users List" (with roles badges, search, and role edit dialog) and "Role Permissions (PBAC)".
    - Role Permissions Matrix featuring role selector, module accordion cards, granular permission checkboxes, toggle all per group, and instant save with snackbar feedback.
    - Dynamic sidebar menu in `NavMenu.razor` filtering links based on active user permissions via `TokenProvider.HasPermission(...)`.
  - Full automated test coverage: `PermissionsTests` (unit testing constants & groupings) and `UsersControllerTests` (integration testing PBAC endpoints, 403 Forbidden enforcement on unauthorized roles, and dynamic permission updates).
- **Enterprise WebUI/UX Overhaul** — Premium visual upgrade and design system modernization across the entire Blazor frontend:
  - Custom design tokens in `wwwroot/css/app.css` including glassmorphism cards (`glass-panel`), card hover lift physics (`hover-lift`), animated glow badges (`pulse-dot`), text gradients, and sleek custom scrollbars.
  - Redesigned Topbar (`MainLayout.razor`): features gradient brand icon, system online status pill with live pulse animation, dark/light mode toggle with smooth transition, notification bell, and user avatar with interactive dropdown profile menu.
  - Enterprise Sidebar (`NavMenu.razor`): categorized into "Main", "Management", and "Developer Tools" with section headers, active route pill styling, and authenticated user footer card.
  - Revamped Executive Dashboard (`Home.razor`): gradient hero welcome banner, 4 KPI metric cards (PBAC Security, Catalog CQRS, Audit Trail, Async Workers), layered architecture explorer, and developer launchpad for instant access to Scalar OpenAPI and Hangfire.
  - Redesigned Auth Screen (`Login.razor`): glassmorphism login card, password reveal toggle, loading spinner state, and quick-fill demo buttons for Admin and Member accounts.
  - Modernized Product Catalog (`Products.razor`): PBAC dynamic guards for Create/Edit/Delete actions, card hover physics, and zero-inventory SVG empty states.

## [1.7.0-rc2] - 2026-10-20

### Added
- **In-App Notification System** — Centralized notification infrastructure supporting targeted user alerts and system-wide broadcast events:
  - `Notification` entity in `CleanArchitecture.Domain.Entities` with `Title`, `Message`, `Type` (Info, Success, Warning, Error), `UserId` (null for broadcast), `IsRead`, `ActionUrl`, `CreatedAt`, and `ReadAt`.
  - `NotificationCreatedEvent` domain event dispatched upon creation.
  - `INotificationService` abstraction in Application layer with `SendAsync`, `BroadcastAsync`, `MarkAsReadAsync`, `MarkAllAsReadAsync`, and `GetUnreadCountAsync`.
  - `NotificationService` implementation in `Infrastructure.Shared` registered as scoped service.
  - MediatR CQRS features: `GetNotificationsQuery` (with pagination & unread filter), `GetUnreadCountQuery`, `MarkNotificationAsReadCommand`, and `MarkAllNotificationsAsReadCommand`.
  - `NotificationsController` in WebAPI with endpoints for retrieving notifications, unread count, and marking notifications as read.
  - Event-driven integrations:
    - MassTransit `ProductCreatedConsumer` automatically broadcasts in-app notification when a new product is added.
    - Hangfire `ExampleJob` automatically broadcasts in-app notification upon background task completion.
  - Modern WebUI Notification Panel & Topbar Bell:
    - Notification bell icon in `MainLayout.razor` with dynamic unread badge counter.
    - Glassmorphism slide-down `NotificationPanel.razor` with relative time ("Just now", "5m ago"), unread indicators, type icons, and one-click mark-as-read with auto-navigation.
    - Periodic background unread polling (every 30s) when user is authenticated.
  - Full automated test coverage: `GetNotificationsQueryValidatorTests` (unit) and `NotificationsControllerTests` (integration).

## [1.7.0-rc1] - 2026-10-20

### Added
- **Dynamic App Settings & Feature Flags Management** — Runtime application configuration and feature toggles stored in the database with caching, fallback, and administrative controls:
  - `AppSetting` domain entity in `CleanArchitecture.Domain.Entities` inheriting `BaseAuditableEntity`, encapsulating `Key`, `Value`, `DataType` (string/boolean/number), `Description`, `Group` (General/Features/Security/System), and `IsReadOnly` safety guard.
  - `AppSettingChangedEvent` domain event dispatched when configuration values change.
  - `IAppSettingsService` abstraction in Application layer with typed `GetAsync<T>`, `IsFeatureEnabledAsync`, and `SetAsync` methods.
  - `DbAppSettingsService` implementation in `Infrastructure.Shared` with in-memory caching (`IMemoryCache`), automatic cache invalidation upon updates, and transparent fallback to `IConfiguration` (`appsettings.json`).
  - MediatR CQRS features: `GetAppSettingsQuery`, `GetAppSettingByKeyQuery`, and `UpdateAppSettingCommand` with `UpdateAppSettingCommandValidator`.
  - EF Core configuration `AppSettingConfiguration` with unique index on `Key`, index on `Group`, and seeded default settings (`General.ApplicationName`, `General.SupportEmail`, `Features.ProductExport.Enabled`, `Features.AuditLogging.Enabled`, `Features.Registration.Enabled`, `Security.MaxFailedAccessAttempts`, `Security.SessionTimeoutMinutes`, `System.TemplateVersion`).
  - `AppSettingsController` in WebAPI with `[Authorize(Roles = "Admin")]` and rate limiting.
  - Interactive Admin WebUI page (`AppSettings.razor`) featuring:
    - Group category filtering chips (`All`, `General`, `Features`, `Security`, `System`)
    - Real-time search by setting key or description
    - Dynamic editor controls based on `DataType`: instant `MudSwitch` toggles for booleans, `MudTextField` with save buttons for numbers and strings
    - Lock indicators and disabled inputs for `IsReadOnly` settings
    - Unsaved changes indicator and instant snackbar feedback
    - Sidebar link in `NavMenu.razor` under the System menu for Administrators
  - Full automated test coverage: `UpdateAppSettingCommandValidatorTests` (unit) and `AppSettingsControllerTests` (integration verifying CRUD, authorization, read-only guards, data type validation, and automatic Phase 2 audit trail logging).

## [1.7.0-beta] - 2026-10-19

### Added
- **Automated Audit Trail System** — Comprehensive change tracking across all domain entities without polluting handlers or domain logic:
  - `AuditLog` entity in `CleanArchitecture.Domain.Entities` storing `EntityName`, `Action` (Created, Updated, Deleted), `PrimaryKey`, `OldValues` (JSON), `NewValues` (JSON), `AffectedColumns`, `UserId`, `UserName`, and UTC `Timestamp`.
  - `IApplicationDbContext.AuditLogs` DbSet registration with indexed columns (`EntityName`, `Action`, `Timestamp`, `UserId`).
  - Extended `AuditableEntityInterceptor` in `Infrastructure.Persistence` to automatically capture inserted, updated, and soft-deleted entities into `AuditLogs` in the exact same atomic database transaction.
  - EF Core migration `AddAuditLogs` with cross-provider support (SQL Server and SQLite).
  - MediatR query `GetAuditLogsQuery` with filtering (`EntityName`, `Action`, `UserId`, date range) and pagination via `PaginatedList<AuditLogDto>`.
  - `AuditLogsController` in WebAPI with `[Authorize(Roles = "Admin")]` and rate limiting.
  - Interactive, modern WebUI page (`AuditLogs.razor`) featuring:
    - Real-time action filtering (All, Created, Updated, Deleted chips)
    - Side-by-side collapsible visual diff viewer (Old Values strikethrough vs New Values highlight)
    - Primary key and affected columns badges
    - Skeleton loading and empty state illustrations
    - Sidebar link in `NavMenu.razor` under the System menu for Administrators
  - Full automated test coverage: `GetAuditLogsQueryValidatorTests` (unit) and `AuditLogsControllerTests` (integration).

## [1.7.0-alpha] - 2026-10-19

### Added
- **Idempotency Key Support** — MediatR pipeline behaviour (`IdempotencyBehaviour<TRequest, TResponse>`) to prevent duplicate transactions (double-submit, network retries):
  - `IIdempotencyService` in Application layer for caching responses with configurable TTL (`Idempotency:CacheDurationHours`, default 24h).
  - `IIdempotencyKeyAccessor` abstraction to isolate ASP.NET Core `HttpContext` from the Application layer.
  - `HttpIdempotencyKeyAccessor` in WebAPI layer extracting `Idempotency-Key` header from HTTP requests.
  - `IdempotencyService` implementation using `IMemoryCache` in `Infrastructure.Shared`.
  - Swagger/Scalar documentation via `IdempotencyKeyOperationFilter` showing the optional `Idempotency-Key` header on all mutating endpoints (`POST`, `PUT`, `DELETE`, `PATCH`).
  - Unit tests in `CleanArchitecture.Application.UnitTests` (`IdempotencyBehaviourTests`).
  - End-to-end integration test in `CleanArchitecture.Application.IntegrationTests` verifying duplicate submission prevention.

### Changed
- **Blazor WebUI Double-Submit Protection**:
  - `CreateProductDialog.razor`: Guard `if (_isSaving) return;` at the very first line before validation to prevent rapid double-click submissions.
  - `EditProductDialog.razor`: Double-submit prevention with loading feedback.
  - `ProductsClient.cs`: Automatically injects a unique `Idempotency-Key` header per mutation request.
- **Integration Test Infrastructure**:
  - Fixed database provider clash between SQL Server and SQLite in `CustomWebApplicationFactory`.
  - Relaxed rate limiting in `Program.cs` during `Testing` environment to prevent 429 false-positives in automated test suites.
  - Added `[JsonConstructor]` to `Result<T>` and parameterless constructor to `PaginatedList<T>` for seamless JSON deserialization.

## [1.6.1] - 2026-08-28

### Changed
- **Hangfire Integration** — Refactored Hangfire background job examples to properly follow Clean Architecture. 
  - Extracted job definitions to `IExampleJob` in the Application layer.
  - Placed job logic inside `ExampleJob` in the Shared Infrastructure layer.
  - Added step-by-step Hangfire implementation documentation in `README.md`.

## [1.6.0] - 2026-08-13

### Added
- **MassTransit Message Bus** — New `CleanArchitecture.Infrastructure.Messaging` project integrating MassTransit v8
  - **Transport switching** via single config key `"MassTransit:Transport"`:
    - `"InMemory"` *(default)* — no external broker, runs anywhere out of the box
    - `"RabbitMQ"` — AMQP production/staging broker (Management UI at `:15672`)
    - `"ActiveMQ"` — Enterprise broker (Admin UI at `:8161`)
  - **Enable/disable toggle** — set `"MassTransit:Enabled": false` to opt-out with zero code changes
  - **Auto-discovery** — all `IConsumer<T>` classes in `Infrastructure.Messaging` assembly are registered automatically
  - **`IEventBus` abstraction** in Application layer — keeps handlers fully decoupled from MassTransit
  - **`ProductCreatedMessage`** integration message contract as canonical example in `Application/Common/Messages/`
  - **`ProductCreatedConsumer`** — demonstrates the Bus → Hangfire handoff pattern (loose coupling)
  - **`MassTransitEventBus`** — thin `IPublishEndpoint` wrapper implementing `IEventBus`

### Changed
- `CreateProductCommandHandler` — injects `IEventBus` and publishes `ProductCreatedMessage` after successful `SaveChangesAsync`
- `docker-compose.yml` — added commented-out RabbitMQ and ActiveMQ service definitions (uncomment to use)
- `Dockerfile` — added `COPY` for new `Infrastructure.Messaging.csproj` in build stage
- `appsettings.json` — added `MassTransit` config section with all transport options and inline documentation
- `README.md` — documented MassTransit feature, architecture layer, consumer guide, and transport switching

### Architecture Notes
- **Domain Event (MediatR)** ≠ **Integration Message (MassTransit)**:
  - `IDomainEvent` + MediatR = in-process, same transaction, in-memory only
  - `IEventBus` + MassTransit = async, cross-consumer, transport-agnostic
- **Hangfire + MassTransit integration**: Consumer receives message → hands off to Hangfire for persistent, retry-able jobs

## [1.5.3] - 2026-05-26

### Changed
- Minor updates and bug fixes.
- General template improvements.

## [1.5.2] - 2026-04-29

### Changed
- **Swashbuckle.AspNetCore v10** — Updated swagger configuration syntax (`OpenApiSecuritySchemeReference`) to support version 10 breaking changes.
- **Scalar API Reference UI** — Hosted `scalar.js` locally instead of relying on external CDN to ensure offline compatibility and avoid rate-limiting.
- **Hangfire** — Fixed `Hangfire` integration test initialization to prevent server startup crashes in the `Testing` environment.

## [1.5.1] - 2026-04-17

### Fixed
- **MudBlazor v9 breaking change** — `Typography` properties (`FontWeight`) changed from `int` to `string`; updated all heading/button/subtitle properties in `MainLayout.razor`
- **Swashbuckle.AspNetCore v10 → v9** — `Microsoft.OpenApi` v3.x removed the `Microsoft.OpenApi.Models` namespace; downgraded to Swashbuckle v9.0.1 which is compatible with the existing `ConfigureSwaggerOptions.cs`
- **Scalar API Reference UI** — `Scalar.AspNetCore` v2.14 bundles the wrong version of `scalar.js` (standalone auto-init instead of programmatic API), causing white screen. Replaced NuGet package with a lightweight CDN-based custom endpoint (`GET /scalar/{documentName}`) that calls `Scalar.createApiReference` directly

## [1.5.0] - 2026-04-16

### Added
- **Refresh Token** system — `POST /api/v1/Auth/refresh` and `POST /api/v1/Auth/revoke` endpoints
- `RefreshToken` entity persisted in IdentityDB with unique index and cascade delete
- Automatic token rotation: every refresh issues a new pair and invalidates the old one
- `AccessTokenExpiryMinutes` (default: 15 min) and `RefreshTokenExpiryDays` (default: 7 days) config keys
- **Integration Tests** scaffold with `CustomWebApplicationFactory` (SQLite in-memory, no SQL Server required)
- Auth integration tests: register, login, refresh rotation, invalid/expired token cases
- Products integration tests: unauthenticated guard, JWT auth, Admin vs Member RBAC

### Changed
- `TokenService` refactored — now accepts `IdentityDbContext` to persist refresh tokens
- `AuthResponse` renamed field `Token` → `AccessToken`; added `RefreshToken` field
- `AuthorizationMessageHandler` in WebUI now intercepts 401 and performs silent refresh automatically
- `AuthClient.LogoutAsync()` now revokes the refresh token server-side before clearing local state
- `TokenProvider` extended: stores `RefreshToken` + `UpdateAccessToken()` for silent refresh flow
- JWT configuration: `ExpirationInDays` replaced with `AccessTokenExpiryMinutes` + `RefreshTokenExpiryDays`

### Migration
```bash
dotnet ef database update \
  --project "src/Infrastructure/CleanArchitecture.Infrastructure.Identity" \
  --startup-project "src/Presentation/CleanArchitecture.WebAPI" \
  --context IdentityDbContext
```

## [1.4.0] - 2026-04-06

### Added
- Integrated Mapster mapping configurations (`IRegister`) with Auto-scan mechanism in Dependency Injection
- Example custom mapping implementation (`ProductMappingConfig.cs`) projecting `Price` to `PriceDisplay` string
- Aesthetic WebUI overhaul (Glassmorphism, dynamic mesh gradients, modern typography using Outfit/Inter, and interactive animations)
- `MultiSelection` support and advanced UI layout for User Management Dashboard (`Users.razor`)
- Custom Badges and Dot Indicators for user roles with premium SaaS look

### Changed
- Refactored `GetProductsListQueryHandler` and `GetProductByIdQueryHandler` to utilize Mapster's `ProjectToType<T>()` instead of manual mapping
- Refactored `UsersController.GetUsers` to utilize Mapster's `.Adapt<List<UserDto>>()` mapping pattern
- Improved Snackbar configuration: transitioned to `TopRight` position with non-duplicate and auto-close settings
- Refined Sidebar navigation with gradient active-states and premium accents

### Fixed
- Resolved `InvalidOperationException` regarding `IAuthenticationService` by migrating from page-level `@attribute [Authorize]` to component-level `<AuthorizeView>`
- Corrected child content parameter name ambiguity in `Users.razor` (Authentication Context vs DataGrid Context)

## [1.3.1] - 2026-04-06

### Fixed
- JWT auth and WebUI fixes

## [1.3.0] - 2026-02-22
### Added
- Role-Based Access Control (RBAC) implementation (Admin/Member roles)
- User Management Dashboard in WebUI (View list and manage roles dynamically)
- `SmtpEmailService` and `IEmailService` for standardized email sending
- Interactive Edit, Delete, and Details Modal Dialogs for Products in WebUI

### Changed
- Converted Products table (`MudDataGrid`) to a responsive layout using `MudCard` with hover animations and skeleton loading

### Fixed
- Fixed compilation error regarding generic definition of `Result<T>` in WebUI architecture

## [1.2.0] - 2026-02-20

### Added
- Visual Studio 2022 full support via `.template.config/ide.host.json` (`createInPlace=true`)
- GitHub Actions CI workflow — automated build and test on every push/PR
- GitHub Actions Publish workflow — auto-publish to NuGet on version tag
- `LICENSE` file (MIT)
- `CHANGELOG.md`
- GitHub Stars and Forks badges in README
- Contributing guide with Fork → Branch → PR workflow

### Changed
- `publish.ps1` — removed hardcoded API key, replaced with `-ApiKey` parameter and confirmation prompt
- README restructured: separated Quick Start for template users vs contributors
- Improved file exclusions in `template.json` (exclude `*.csproj`, `publish.ps1`, log files)
- `primaryOutputs` in `template.json` updated with host conditions

### Fixed
- Visual Studio creating empty solution when using template — resolved with `ide.host.json`

## [1.1.5] - 2026-02-18

### Added
- Unit tests for `UpdateProduct` command and validator
- Integration test project scaffolding

### Changed
- Updated README with latest project structure

## [1.1.4] - 2026-02-10

### Added
- `UpdateProduct` command with FluentValidation
- Unit of Work pattern
- OpenTelemetry integration for distributed tracing
- Serilog file sink configuration

### Changed
- Separated Identity and Application databases
- Improved Scalar UI JWT Bearer authentication flow

## [1.0.0] - 2026-01-20

### Added
- Initial release
- Clean Architecture solution structure (Domain, Application, Infrastructure, Presentation)
- CQRS with MediatR
- Entity Framework Core with SQL Server
- ASP.NET Core Identity with JWT Bearer authentication
- FluentValidation pipeline behavior
- AutoMapper
- Scalar UI API documentation
- Health checks
- Soft delete and audit trail
- Docker support
- xUnit test projects

[Unreleased]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.5.3...HEAD
[1.5.3]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.5.2...v1.5.3
[1.5.2]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.5.1...v1.5.2
[1.5.1]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.5.0...v1.5.1
[1.5.0]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.4.0...v1.5.0
[1.4.0]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.3.1...v1.4.0
[1.3.1]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.3.0...v1.3.1
[1.3.0]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.2.0...v1.3.0
[1.2.0]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.1.5...v1.2.0
[1.1.5]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.1.4...v1.1.5
[1.1.4]: https://github.com/MinimDev/dotnet-clean-architecture-template/compare/v1.0.0...v1.1.4
[1.0.0]: https://github.com/MinimDev/dotnet-clean-architecture-template/releases/tag/v1.0.0
