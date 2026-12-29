# 🧩 Implementation Plan — v1.11.0 "Modular Template Parameters & Multi-Database Support"

> **Target Version:** `1.11.0` (baseline: `v1.10.0` + Dependabot OSS alignment `fd1b404`)  
> **Release Date:** 2026-12-29  
> **Status:** ✅ **Completed & Verified (106/106 Tests Passing · Multi-DB & Extreme Matrix Verified · 0 Vulnerable Packages)**  
> **Scope:** Modular `dotnet new` & Visual Studio / Rider Wizard Parameters (`--database`, `--use-webui`, `--include-sample`, `--use-messaging`, `--use-hangfire`, `--use-otel`, `--include-docker`, `--include-tests`) + ArchStudio *New Solution Wizard*

---

## 📊 Overall Execution Status

### A. Template Repository (`CleanArchitechtureTemplateSolution`)

| Stage | Feature / Area | Status | Commit |
|---|---|---|---|
| **M0** | Dependency & OSS license safeguard (`MassTransit*` aligned on `8.5.13` Apache-2.0, `.NET 10` pins, Dependabot major-version guards) | ✅ Completed | `fd1b404` |
| **M1** | Conditional Template Engine foundation (`SpecialCustomOperations`, `ide.host.json`, `dotnetcli.host.json`, `Directory.Build.props` `<DefineConstants>`) + `--include-docker` (`-dk`) & `--include-tests` (`-t`) | ✅ Completed | `cede51c` |
| **M2** | `--use-webui` (`-ui`) parameter to toggle `CleanArchitecture.WebUI` (Blazor Server + `MudBlazor`) | ✅ Completed | `fc5bde9` |
| **M3** | `--use-otel` (`-otel`) parameter to toggle OpenTelemetry tracing, metrics, and OTLP logging across `WebAPI` & `WebUI` | ✅ Completed | `7c37fd7` |
| **M4** | `--use-messaging` (`-msg`) parameter to toggle `CleanArchitecture.Infrastructure.Messaging` (MassTransit) with in-process `NullEventBus` fallback | ✅ Completed | `4def187` |
| **M5** | `--use-hangfire` (`-hf`) parameter to toggle Hangfire server, dashboard, `JobsController`, `Permissions.Jobs`, & transitive `Newtonsoft.Json 13.0.4` security pin | ✅ Completed | `46f84fe` |
| **M6** | `--include-sample` (`-s`) parameter for clean *blank-slate* projects (strips sample `Product` vertical slice while preserving passing `CoreEntityTests` & integration tests) | ✅ Completed | `eb2e64b` |
| **M7** | `--database` (`-db`: `sqlserver` \| `postgresql` \| `sqlite`) across EF Core, Identity, Design-Time Factories, Hangfire Storage, Docker Compose, & Dev Auto-Schema | ✅ Completed | `45266d9` |
| **M8** | 3-Way Extreme Combination Matrix Verification, `README.md` / `CHANGELOG.md` / `ARCHITECTURE.md` update, and package bump to `1.11.0` | ✅ Completed | `8e31152` |

### B. Companion Desktop Scaffolder (`minimdev-clean-architecture-scaffolder` — ArchStudio)

| Stage | Feature / Area | Status | Commit |
|---|---|---|---|
| **AS-1** | Interactive **✨ New Solution Wizard** (`NewSolutionModal.razor`) for `v1.11.0` parameters + automatic API-only (`--use-webui false`) & blank-slate (`--include-sample false`) workspace detection | ✅ Completed | `ea1545e` |
| **AS-2** | Fix Windows unpackaged startup crash (`CoreMessagingXP.dll` `0xC0000602` duplicate WindowsAppSDK bootstrap) & upgrade `MauiVersion` to `10.0.130` (`0 Warning`, `0 Error`) | ✅ Completed | `7ab520a` |

---

## 1. Tujuan & Latar Belakang Arsitektur

Pada `v1.10.0`, seluruh pengguna yang menjalankan `dotnet new cleanarch` atau membuat proyek lewat Visual Studio selalu menerima arsitektur monolitik penuh (*SQL Server + Blazor WebUI + MassTransit + Hangfire + OpenTelemetry + Docker + Sample Product*). Dalam praktiknya:

1. **Kebutuhan Backend REST API / Microservice:** Banyak tim menggunakan frontend terpisah (React, Next.js, Vue, Angular, Flutter) sehingga tidak membutuhkan `CleanArchitecture.WebUI`.
2. **Kebutuhan *Blank-Slate* (Kanvas Bersih):** Developer yang sudah memiliki **ArchStudio** ingin memulai solusi baru tanpa harus menghapus contoh `Product` (`Product.cs`, `Features/Products/*`, `ProductsController`, `Products.razor`, `ProductTests`) secara manual.
3. **Fleksibilitas Database (`SQL Server`, `PostgreSQL`, `SQLite`):** Banyak deployment Linux/Cloud memilih **PostgreSQL** (`Npgsql`), sementara PoC/aplikasi ringan memilih **SQLite** lokal tanpa ketergantungan container database.
4. **Efisiensi Footprint Infrastruktur:** Proyek CRUD sederhana sering tidak membutuhkan broker eksternal (`MassTransit`), scheduler database (`Hangfire`), atau stack `OpenTelemetry`.

**Prinsip Desain Utama v1.11.0:**
- **Zero Dead Code & Zero Unused Packages:** Fitur yang dimatikan (`false`) dihapus bersih baik dari level folder proyek, `.sln`, `.csproj`, `Directory.Packages.props`, `appsettings*.json`, maupun `docker-compose.yml` — tanpa meninggalkan komentar `#if` pada proyek hasil scaffold.
- **100% Source-Repo Testability:** Repositori template sendiri tetap dapat langsung di-*build* dan menjalankan seluruh **106 automated tests** tanpa perlu di-scaffold terlebih dahulu.

---

## 2. Spesifikasi 8 Parameter Modular

Seluruh parameter didefinisikan di [`.template.config/template.json`](../../.template.config/template.json), dipetakan ke UI checkbox/dropdown Visual Studio & JetBrains Rider melalui [`.template.config/ide.host.json`](../../.template.config/ide.host.json), serta memiliki alias CLI pendek di [`.template.config/dotnetcli.host.json`](../../.template.config/dotnetcli.host.json):

| Symbol ID | CLI Long Flag | Short | Tipe | Default | Efek Saat Dinonaktifkan / Diubah |
|---|---|---|---|---|---|
| `Database` | `--database` | `-db` | `choice`: `sqlserver` \| `postgresql` \| `sqlite` | `sqlserver` | Mengganti provider EF Core (`Persistence` & `Identity`), storage Hangfire (`SqlServer` / `PostgreSql` / `InMemory`), service DB di `docker-compose.yml`, serta mengecualikan folder `Migrations/` bawaan SQL Server ketika memilih `postgresql`/`sqlite`. |
| `UseWebUI` | `--use-webui` | `-ui` | `bool` | `true` | Mengecualikan proyek `CleanArchitecture.WebUI`, entri `.sln`, dan paket `MudBlazor`. |
| `IncludeSample` | `--include-sample` | `-s` | `bool` | `true` | Mengecualikan seluruh vertical slice `Product` (`Entity`, `Status`, `Event`, `Features/Products`, `ProductConfiguration`, `ProductsController`, halaman Blazor `Products`, consumer, dan `ProductTests`). |
| `UseMessaging` | `--use-messaging` | `-msg` | `bool` | `true` | Mengecualikan proyek `CleanArchitecture.Infrastructure.Messaging` & paket `MassTransit*`; otomatis memakai fallback in-process [`NullEventBus`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/NullEventBus.cs). |
| `UseHangfire` | `--use-hangfire` | `-hf` | `bool` | `true` | Mengecualikan `HangfireSetupExtensions`, `JobsController`, `IExampleJob`, `ExampleJob`, `Permissions.Jobs`, link dashboard di WebUI, dan paket `Hangfire.*`. |
| `UseOpenTelemetry` | `--use-otel` | `-otel` | `bool` | `true` | Menghapus blok instrumentasi `OpenTelemetry` dan paket `OpenTelemetry.*` dari `WebAPI` & `WebUI`. |
| `IncludeDocker` | `--include-docker` | `-dk` | `bool` | `true` | Mengecualikan `Dockerfile`, `.dockerignore`, `docker-compose.yml`, dan `.env.example`. *(Menggunakan `-dk` agar tidak bentrok dengan global flag `-d` / `--diagnostics` milik `dotnet new`).* |
| `IncludeTests` | `--include-tests` | `-t` | `bool` | `true` | Mengecualikan seluruh folder `tests/**`, proyek test di `.sln`, dan grup paket testing di `Directory.Packages.props`. |

Computed symbols turunan di `template.json`:
- `UseSqlServer` = `(Database == "sqlserver")`
- `UsePostgreSql` = `(Database == "postgresql")`
- `UseSqlite` = `(Database == "sqlite")`

---

## 3. Desain Teknis Conditional Template Engine

### 3.1 Mekanisme Dual-Build (`Directory.Build.props`)

Agar C# compiler mengenali seluruh blok `#if (...)` saat kita membangun `CleanArchitecture.sln` langsung di repositori Git, tetapi tidak membocorkan simbol tersebut ke proyek pengguna, [`Directory.Build.props`](../../Directory.Build.props) menggunakan blok `<!--#if (false)-->`:

```xml
<!--#if (false)-->
<PropertyGroup>
  <DefineConstants>$(DefineConstants);IncludeDocker;IncludeTests;UseWebUI;UseOpenTelemetry;UseMessaging;UseHangfire;IncludeSample;UseSqlServer</DefineConstants>
</PropertyGroup>
<!--#endif-->
```

- **Saat `dotnet build` di repo template:** MSBuild menganggap `<!--#if (false)-->` sebagai komentar XML biasa sehingga `<DefineConstants>` aktif.
- **Saat `dotnet new cleanarch` dijalankan user:** `.NET Template Engine` mengevaluasi `<!--#if (false)-->`, menghapus seluruh blok `<DefineConstants>` tersebut, dan mengevaluasi/menghapus semua direktif `#if` di seluruh file target.

### 3.2 Sintaks Kondisional per Ekstensi File

| Tipe File | Sintaks Direktif Template Engine | Mekanisme |
|---|---|---|
| `.cs` | `#if (Symbol)` / `#elif` / `#else` / `#endif` | Built-in C# preprocessor + Template Engine |
| `.csproj`, `.props` | `<!--#if (Symbol)-->` / `<!--#elseif-->` / `<!--#else-->` / `<!--#endif-->` | Built-in XML comment processor |
| `.sln` | `#if (Symbol)` / `#endif` | Built-in `.sln` `#` comment processor |
| `.json` (`appsettings*.json`) | `//#if (Symbol)` / `////#elseif` (+ `//` uncommenting) / `//#endif` | Built-in JSON comment processor (tetap valid diparse `System.Text.Json` di source repo) |
| `.yml`, `Dockerfile` | `#+#if (Symbol)` / `#+#elseif` / `#+#else` / `#+#endif` | Built-in hash-plus comment processor |
| `.razor` | `@*#if (Symbol)*@` ... `@*#endif*@` (markup) & `#if` ... `#endif` (`@code`) | `SpecialCustomOperations` (`style: line, token: "@*"` + `style: custom`) |
| `.env.example` | `#if (Symbol)` / `#elseif` / `#endif` | `SpecialCustomOperations` (`style: line, token: "#"`) |

---

## 4. Rincian Implementasi Bertahap (`M1` – `M8`)

### M1 — Fondasi Engine, `--include-docker` & `--include-tests` (`cede51c`)
- Menambahkan [`dotnetcli.host.json`](../../.template.config/dotnetcli.host.json), memperbarui [`ide.host.json`](../../.template.config/ide.host.json) dan [`template.json`](../../.template.config/template.json) (`SpecialCustomOperations` untuk `**/*.razor` dan `.env.example`).
- Memperbaiki bug `COPY --from=build /app/publish .` pada [`Dockerfile`](../../Dockerfile).
- Membungkus 3 proyek test di [`CleanArchitecture.sln`](../../CleanArchitecture.sln) dan grup paket `Testing` di [`Directory.Packages.props`](../../Directory.Packages.props) dengan `IncludeTests`.

### M2 — Parameter `--use-webui` (`fc5bde9`)
- Mengecualikan `src/Presentation/CleanArchitecture.WebUI/**` saat `!UseWebUI`, membungkus GUID proyek `WebUI` di [`CleanArchitecture.sln`](../../CleanArchitecture.sln), dan membungkus `MudBlazor` di [`Directory.Packages.props`](../../Directory.Packages.props).

### M3 — Parameter `--use-otel` (`7c37fd7`)
- Membungkus paket `OpenTelemetry.*` di [`Directory.Packages.props`](../../Directory.Packages.props), [`CleanArchitecture.WebAPI.csproj`](../../src/Presentation/CleanArchitecture.WebAPI/CleanArchitecture.WebAPI.csproj), dan [`CleanArchitecture.WebUI.csproj`](../../src/Presentation/CleanArchitecture.WebUI/CleanArchitecture.WebUI.csproj).
- Membungkus `#region OpenTelemetry` di [`WebAPI/Program.cs`](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs) & [`WebUI/Program.cs`](../../src/Presentation/CleanArchitecture.WebUI/Program.cs) serta konfigurasi `"OpenTelemetry"` di `appsettings.json`.

### M4 — Parameter `--use-messaging` & `NullEventBus` (`4def187`)
- Menambahkan [`NullEventBus.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/NullEventBus.cs) dan mendaftarkan `services.TryAddScoped<IEventBus, NullEventBus>()` di [`Shared/DependencyInjection.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/DependencyInjection.cs) (sekaligus mencegah kegagalan DI ketika `"MassTransit:Enabled": false`).
- Mengecualikan `CleanArchitecture.Infrastructure.Messaging/**`, paket `MassTransit*`, `AddMessaging()` di `WebAPI/Program.cs`, dan baris `COPY` Messaging di `Dockerfile` ketika `!UseMessaging`.

### M5 — Parameter `--use-hangfire` (`46f84fe`)
- Mengecualikan [`HangfireSetupExtensions.cs`](../../src/Presentation/CleanArchitecture.WebAPI/Infrastructure/HangfireSetupExtensions.cs), [`JobsController.cs`](../../src/Presentation/CleanArchitecture.WebAPI/Controllers/JobsController.cs), `IExampleJob.cs`, dan `ExampleJob.cs` ketika `!UseHangfire`.
- Menghapus referensi `Hangfire.Core` yang tidak terpakai dari `CleanArchitecture.Infrastructure.Messaging.csproj` dan `ProductCreatedConsumer.cs` agar `UseMessaging=true` + `UseHangfire=false` benar-benar independen.
- Memindahkan `Newtonsoft.Json 13.0.4` ke grup **Transitive Security Pins** di [`Directory.Packages.props`](../../Directory.Packages.props) untuk mencegah resolusi transitif `Newtonsoft.Json 11.0.1` (`NU1903`) saat `UseMessaging=false` dan `UseHangfire=true`.
- Membungkus `Permissions.Jobs` di `Application` & `WebUI`, serta menu Hangfire di `NavMenu.razor`, `CommandPalette.razor`, dan `Home.razor`.

### M6 — Parameter `--include-sample` (`eb2e64b`)
- Mengecualikan seluruh file contoh `Product` (Domain, Application CQRS, Persistence Configuration & initial SQL Server `Migrations`, MassTransit Consumer, `ProductsController`, halaman/client `WebUI`, serta `ProductTests` & `ProductsControllerTests`) ketika `!IncludeSample`.
- Memisahkan unit test entitas inti (`AppSetting` & `Notification`) ke [`CoreEntityTests.cs`](../../tests/CleanArchitecture.Domain.UnitTests/Entities/CoreEntityTests.cs) dan me-refactor [`DomainEventPublishingBehaviourTests.cs`](../../tests/CleanArchitecture.Application.UnitTests/Common/Behaviours/DomainEventPublishingBehaviourTests.cs) agar tidak bergantung pada `Product`, sehingga ke-3 proyek test tetap memiliki test aktif dan lulus 100% pada mode *blank-slate*.

### M7 — Parameter `--database` (`sqlserver` | `postgresql` | `sqlite`) (`45266d9`)
- Menambahkan dukungan `Npgsql.EntityFrameworkCore.PostgreSQL` (`10.0.4`), `Hangfire.PostgreSql` (`1.21.1`), dan `Hangfire.InMemory` (`1.0.0`) di [`Directory.Packages.props`](../../Directory.Packages.props).
- Menyesuaikan [`Persistence/DependencyInjection.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/DependencyInjection.cs), [`ApplicationDbContextFactory.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/ApplicationDbContextFactory.cs), [`Identity/DependencyInjection.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/DependencyInjection.cs), [`IdentityDbContextFactory.cs`](../../src/Infrastructure/CleanArchitecture.Infrastructure.Identity/IdentityDbContextFactory.cs), dan [`HangfireSetupExtensions.cs`](../../src/Presentation/CleanArchitecture.WebAPI/Infrastructure/HangfireSetupExtensions.cs).
- Menambahkan auto-schema bootstrap (`EnsureCreatedAsync()`) di `Development` pada [`WebAPI/Program.cs`](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs) apabila belum ada EF Core migrations (`!db.Database.GetMigrations().Any()`).
- Memperbarui [`CustomWebApplicationFactory.cs`](../../tests/CleanArchitecture.Application.IntegrationTests/CustomWebApplicationFactory.cs) agar memfilter descriptor berdasarkan nama assembly provider EF Core (`Microsoft.EntityFrameworkCore.SqlServer`, `Npgsql.EntityFrameworkCore.PostgreSQL`, `Microsoft.EntityFrameworkCore.Sqlite`) tanpa menyentuh service aplikasi.
- Menyesuaikan `appsettings.json`, `appsettings.Development.json`, [`docker-compose.yml`](../../docker-compose.yml), dan [`.env.example`](../../.env.example) untuk ketiga database.

---

## 5. Hasil Verifikasi Matriks Kombinasi (`M8` — `8e31152`)

Pengujian dilakukan langsung dari paket hasil `dotnet pack` (`Minimdev.CleanArchitecture.Template.1.11.0.nupkg`):

| Skenario Matriks | Parameter CLI | Build | Vulnerability Scan | Automated Tests |
|---|---|---|---|---|
| **Matrix A — Ultra-Minimal Blank SQLite API** | `-db sqlite -ui false -msg false -hf false -otel false -s false -dk false` | ✅ `0 Error` | ✅ `0 Vulnerable` | ✅ **All Passing** |
| **Matrix B — PostgreSQL Microservice Backend** | `-db postgresql -ui false -s false -msg true -hf true -otel true -dk true` | ✅ `0 Error` | ✅ `0 Vulnerable` | ✅ **All Passing** |
| **Matrix C — Full-Stack Default SQL Server** | *(default semua fitur aktif)* | ✅ `0 Error` | ✅ `0 Vulnerable` | ✅ **106/106 Passing** |
| **Matrix D — No-Tests Fast Prototype** | `--include-docker false --include-tests false` | ✅ `0 Error` | ✅ `0 Vulnerable` | *(Excluded cleanly)* |

---

## 6. Integrasi Ekosistem `ArchStudio` Scaffolder

Pada repositori pendamping `minimdev-clean-architecture-scaffolder`:
1. **✨ New Solution Wizard (`NewSolutionModal.razor`, commit `ea1545e`):** Dialog GUI di sidebar untuk memilih *Solution Name*, *Parent Folder*, *Database Provider*, dan ke-7 checkbox fitur modular `v1.11.0`, lengkap dengan preview perintah `dotnet new cleanarch` dan eksekusi *1-click Create & Open Workspace*.
2. **Modular Workspace Detection (`AppState.cs`, `LayerSelector.razor`, `CodeGenerator.cs`):** Mendeteksi secara otomatis apabila workspace dibuat dengan `--use-webui false` atau `--include-sample false`, menonaktifkan opsi WebUI tanpa membuat folder palsu ataupun error injeksi.
3. **Perbaikan Startup Windows Unpackaged (`ArchStudio.csproj`, commit `7ab520a`):** Menonaktifkan duplikasi `WindowsAppSdkBootstrapInitialize` saat `WindowsAppSDKSelfContained=true` dan menaikkan `MauiVersion` ke `10.0.130` + `Microsoft.Extensions.Validation 10.0.16` (`0 Warning`, `0 Error`).
