# 🛡️ Implementation Plan — v1.10.0 "Hardening & Consistency"

> **Target Version:** `1.10.0` (baseline: `v1.9.1`, commit `2220404`)  
> **Release Date:** 2026-12-28  
> **Status:** ✅ **Completed & Verified (105/105 Tests Passing · 0 Vulnerable Packages)**  
> **Scope:** P1 (Security & Quick Fixes) → P2 (CQRS Consistency, Central Package Management & Runtime/DX Polish)

---

## 📊 Overall Execution Status

| Task | Feature / Area | Status | Commit |
|---|---|---|---|
| **P1-1** | Eliminate vulnerable transitive dependencies & replace legacy `Microsoft.AspNetCore.Http` with `FrameworkReference` (`SEC-08`) | ✅ Completed | `5033c23` |
| **P1-2** | Environment-aware `IdentityDatabaseSeeder` (demo users in `Development` only; `Seed:Admin:*` in `Production`) (`SEC-01`) | ✅ Completed | `cf6c3b5` |
| **P1-3** | Fail-fast `JwtSecretValidator` at startup & externalized secrets (`.env.example`) (`SEC-02`) | ✅ Completed | `0cf63e7` |
| **P1-4** | Parameterized Hangfire DB bootstrap, gated dashboard, and PBAC `Permissions.Jobs.Manage` on `JobsController` (`SEC-06`, `SEC-07`) | ✅ Completed | `a4cbb21` |
| **P1-5** | Sanitized non-dev 500 responses with `traceId` & removed generic `catch (Exception)` from 12 handlers (`SEC-05`, `REL-01`) | ✅ Completed | `28f6b1c` |
| **P1-6** | Per-client IP rate limiting (`ForwardedHeaders`) & Identity account lockout (`SEC-04`) | ✅ Completed | `c8922f7` |
| **P1-7** | User/type-scoped idempotency cache, SHA-256 payload fingerprint (`422`), and per-key in-flight `SemaphoreSlim` lock (`SEC-03`) | ✅ Completed | `76a72fd` |
| **P1-8** | Real `Domain.UnitTests` entity invariant suite & full test + vulnerability audit gate in GitHub Actions CI | ✅ Completed | `53fa9b6` |
| **P2-1** | CQRS Data Access Split (Option A), post-commit domain event queue, `UnitOfWork` lifecycle fix (`REL-03`), & `DataAccessConventionTests` | ✅ Completed | `d14ec6e` |
| **P2-2** | Central Package Management (`Directory.Packages.props`), pure 0-package `Domain` layer, fixed non-root `Dockerfile` (`REL-02`, `SEC-10`), & Dependabot | ✅ Completed | `cd53ed6` |
| **P2-3** | Runtime hardening (`Registration:Enabled`, `UseHsts()`, startup crash non-zero exit `REL-04`) | ✅ Completed | `91965c4` |
| **P2-4** | Documentation sync, ArchStudio `.sbn` & DI repository sync (`a3a786a`), and Clickable CLI Startup URL Banner (`9b5f86b`) | ✅ Completed | `40f48d5` |

---

## 0. Keputusan yang Perlu Persetujuan Anda

| # | Keputusan | Rekomendasi | Alternatif |
|---|---|---|---|
| D1 | **Pola data access** (lihat §2) | **Opsi A** — pisah CQRS: *write* lewat `IUnitOfWork`+`IRepository<T>`, *read* lewat `IApplicationDbContext` (read-only) | Opsi B: satu pola (`IApplicationDbContext` saja) |
| D2 | **Nomor versi** | **`v1.10.0`** (ada perubahan perilaku default: seeding, dashboard Hangfire, detail error, signature `IApplicationDbContext`) | `v1.9.2` jika `SaveChangesAsync` tidak dihapus dari `IApplicationDbContext` (varian "A-lite") |
| D3 | **Dashboard Hangfire di luar Development** | Nonaktif by default, bisa diaktifkan lewat config | Selalu aktif + Basic Auth |
| D4 | **Seeding user demo di Production** | Hanya `Development`; Production hanya seed admin dari env var `Seed__Admin__*` | Tetap seed, tapi password wajib dari config |

> [!NOTE]
> Karena ini **template** (kode disalin ke proyek pengguna, bukan library), perubahan signature interface hanya memengaruhi proyek baru yang di-scaffold. Proyek lama tidak rusak.

---

## 1. Temuan Keamanan

### 1.1 Ringkasan

| ID | Severity | Temuan | Lokasi | Prioritas |
|---|---|---|---|---|
| SEC-01 | 🔴 High | Akun `admin@localhost`/`Admin123!` & `member@localhost`/`Member123!` ter-seed di **semua** environment selain `Testing` (termasuk Production) | [Program.cs L318-L355](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs#L318-L355) | P1 |
| SEC-02 | 🔴 High | JWT secret placeholder ter-commit di `appsettings.json` & `docker-compose.yml`, **tanpa validasi startup**. Jika lupa diganti, siapa pun bisa memalsukan token (termasuk klaim permission/Admin) | [appsettings.json](../../src/Presentation/CleanArchitecture.WebAPI/appsettings.json), [docker-compose.yml](../../docker-compose.yml) | P1 |
| SEC-03 | 🟠 Medium | **Cache idempotency tidak di-scope per user & tipe request.** Key cache hanya `idempotency:{key}`. User B yang memakai key yang sama mendapat response user A (kebocoran data) atau command B **tidak dieksekusi** (silent drop); mismatch tipe → deserialisasi `TResponse` salah. Berlaku juga untuk GET jika header dikirim | [IdempotencyService.cs L80-L81](../../src/Infrastructure/CleanArchitecture.Infrastructure.Shared/Services/IdempotencyService.cs#L80-L81), [HttpIdempotencyKeyAccessor.cs](../../src/Presentation/CleanArchitecture.WebAPI/Services/HttpIdempotencyKeyAccessor.cs) | P1 |
| SEC-04 | 🟠 Medium | **Rate limiter bersifat global, bukan per-client.** `AddFixedWindowLimiter("auth")` memakai satu partisi bersama → 10 request/menit *total seluruh pengguna*. Satu penyerang bisa membuat login semua orang 429 (DoS). Selain itu `CheckPasswordSignInAsync(..., lockoutOnFailure: false)` → tidak ada lockout per akun | [Program.cs L113-L151](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs#L113-L151), [AuthController.cs L90](../../src/Presentation/CleanArchitecture.WebAPI/Controllers/AuthController.cs#L90) | P1 |
| SEC-05 | 🟠 Medium | **Kebocoran detail internal.** (a) Middleware mengirim `exception.Message` sebagai `Details` untuk HTTP 500 di semua environment. (b) 12 handler `catch (Exception ex)` mengembalikan `ex.Message` ke klien (pesan SQL/EF dapat bocor) **dan** menelan exception sehingga tidak pernah ter-log | [ExceptionHandlingMiddleware.cs L62-L66](../../src/Presentation/CleanArchitecture.WebAPI/Middleware/ExceptionHandlingMiddleware.cs#L62-L66), 12 handler di `Application/Features/**` | P1 |
| SEC-06 | 🟡 Low-Med | SQL ter-interpolasi saat auto-create database Hangfire (`CREATE DATABASE [{dbName}]`); startup juga mewajibkan hak `CREATE DATABASE` (melanggar least-privilege) | [Program.cs L195-L204](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs#L195-L204) | P1 |
| SEC-07 | 🟡 Low-Med | Dashboard Hangfire tanpa kebijakan eksplisit. ⚠️ **Koreksi analisa sebelumnya:** default Hangfire sebenarnya *local-only*, bukan terbuka. Risiko nyata: di belakang reverse proxy semua request tampak berasal dari loopback (bypass), dan tidak ada jalur akses remote yang sah | [Program.cs L288-L291](../../src/Presentation/CleanArchitecture.WebAPI/Program.cs#L288-L291) | P1 |
| SEC-08 | 🟡 Low | Warning kerentanan transitif `NU1902` (`WebUtilities 2.3.13` via `Microsoft.AspNetCore.Http 2.3.x` legacy) dan `NU1903` (`Cryptography.Pkcs/Xml`) | semua `.csproj` | P1 |
| SEC-09 | 🟡 Low | Self-registration terbuka tanpa konfirmasi email & tanpa flag untuk mematikannya | [AuthController.cs L40-L75](../../src/Presentation/CleanArchitecture.WebAPI/Controllers/AuthController.cs#L40-L75) | P2 |
| SEC-10 | 🟡 Low | `Dockerfile` berjalan sebagai **root**; `docker-compose.yml` memakai `SA` + `ASPNETCORE_ENVIRONMENT=Development` + secret hard-coded (aman untuk lokal, berbahaya bila disalin ke prod) | [Dockerfile](../../Dockerfile), [docker-compose.yml](../../docker-compose.yml) | P2 |
| SEC-11 | ⚪ Info | `JobsController` memakai `[Authorize(Roles="Admin")]` (bukan PBAC seperti klaim template); tidak ada `UseHsts()` di WebAPI; `AllowedHosts: "*"` | beberapa file | P2 |

### 1.2 Temuan Keandalan Terkait (bukan keamanan murni, tapi ditemukan saat audit)

| ID | Temuan | Dampak |
|---|---|---|
| REL-01 | **Domain event bisa ter-publish padahal `SaveChanges` gagal.** `CreateProductCommandHandler` menangkap exception → mengembalikan `Failure`. Entitas `Product` (state `Added`) tetap di-track EF Core, lalu `DomainEventPublishingBehaviour` memanggil `GetAndClearDomainEvents()` dan mem-publish `ProductCreatedEvent` untuk produk yang **tidak pernah tersimpan**. Komentar di `UnitOfWork` yang menyatakan "event tidak diproses jika penyimpanan gagal" tidak berlaku selama handler menelan exception | Notifikasi/consumer menerima event "hantu" |
| REL-02 | **`Dockerfile` kemungkinan gagal build.** `TargetFramework` hanya didefinisikan di `Directory.Build.props`, tetapi tahap `restore` hanya menyalin `.sln` + `.csproj` (file props baru disalin setelah restore, via `COPY . .`) | `docker build` gagal / `docker-compose up` tidak jalan. *Perlu dikonfirmasi dengan `docker build`; setelah CPM, `Directory.Packages.props` juga wajib disalin* |
| REL-03 | `UnitOfWork.Dispose()` men-dispose `DbContext` yang dimiliki DI container (bukan miliknya) | Rawan *ObjectDisposedException* bila ada konsumen lain pada scope yang sama |
| REL-04 | `Program.cs` membungkus `app.Run()` dengan `catch (Exception)` → `Console.WriteLine` lalu proses **exit code 0** | Orchestrator (Docker/K8s) menganggap start sukses |

### 1.3 Sudah Diverifikasi Baik ✅

- Parameter validasi JWT ketat (issuer, audience, lifetime, `ClockSkew = 0`).
- Seluruh controller konsisten `[Authorize]` + `[HasPermission]`; hanya `register/login/refresh` anonim, dan ketiganya di-rate-limit.
- `UseOutputCache()` diletakkan **setelah** `UseAuthorization()` dan data produk tidak spesifik-user → tidak ada risiko cache poisoning lintas user pada endpoint saat ini.
- CORS memakai whitelist origin eksplisit.

> [!IMPORTANT]
> **Di luar cakupan audit ini** (belum direview mendalam): `TokenService` (penyimpanan/hash refresh token), penyimpanan token di WebUI, dan kebijakan password Identity. Direkomendasikan sebagai audit lanjutan.

---

## 2. Dual Data Access Pattern — Diperjelas

### 2.1 Kondisi Aktual (hasil pemetaan kode)

Kedua abstraksi **di-register Scoped dan menunjuk ke satu instance `ApplicationDbContext` yang sama** ([DependencyInjection.cs L32-L36](../../src/Infrastructure/CleanArchitecture.Infrastructure.Persistence/DependencyInjection.cs#L32-L36)). Artinya satu `ChangeTracker`, satu transaksi implisit, tidak ada risiko data tidak sinkron. Masalahnya bukan di mekanisme, melainkan **tidak ada aturan kapan memakai yang mana**:

| Konsumen | Memakai | Peran |
|---|---|---|
| `Create/Update/DeleteProductCommandHandler` | `IUnitOfWork` + `IRepository<Product>` | Write (aggregate) |
| `GetProductsList/GetProductById/GetAuditLogs/GetAppSettings/GetAppSettingByKey/GetNotifications/GetUnreadCount` | `IApplicationDbContext` | Read ✅ |
| `MarkNotificationAsRead`, `MarkAllNotificationsAsRead`, `UpdateAppSetting` | `IApplicationDbContext` + `SaveChangesAsync()` langsung | **Write, melewati UoW** ⚠️ |
| `DbAppSettingsService`, `NotificationService` (Infrastructure.Shared) | `IApplicationDbContext` (+ save) | Write ⚠️ |
| `DomainEventPublishingBehaviour` | `IUnitOfWork.GetAndClearDomainEvents()` | Cross-cutting |

```mermaid
flowchart LR
    subgraph App["Application layer"]
        CMD["Command Handler (Products)"]
        CMD2["Command Handler (Notifications, AppSettings)"]
        QRY["Query Handler"]
        BEH["DomainEventPublishingBehaviour"]
    end
    UOW["IUnitOfWork / IRepository&lt;T&gt;"]
    CTX["IApplicationDbContext"]
    DB[("ApplicationDbContext<br/>(1 instance per scope)")]

    CMD --> UOW --> DB
    CMD2 -. "SaveChanges langsung (inkonsisten)" .-> CTX --> DB
    QRY --> CTX
    BEH --> UOW
```

### 2.2 Masalah yang Ditimbulkan

1. **Dua "pintu" `SaveChangesAsync`** (`IUnitOfWork` dan `IApplicationDbContext`) → pengembang baru tidak tahu mana yang benar; behaviour pipeline hanya mengenal UoW.
2. **Application layer bergantung pada EF Core** (`IApplicationDbContext` mengekspos `DbSet<T>`; handler memakai `AsNoTracking`, `FirstOrDefaultAsync`, `ProjectToType`). Ini kompromi pragmatis yang umum, tetapi harus **dinyatakan sebagai keputusan sadar**, bukan kebetulan.
3. **`IRepository<T>` hanya dipakai 3 handler** dan punya API terbatas (`GetAllAsync` memuat seluruh tabel) — tidak cocok untuk query/pagination.
4. **Scaffolder ArchStudio** menghasilkan `I{Entity}Repository` + `{Entity}Repository` kustom, tetapi `UnitOfWork.Repository<T>()` selalu membuat `Repository<T>` generik via `Activator` → repository kustom hasil scaffold **tidak dikonsumsi** kecuali di-register manual. *(Perlu dikonfirmasi: apakah scaffolder me-register-nya.)*
5. **Testability tidak merata:** command Products bisa di-unit-test dengan mock `IRepository`; command Notifications/AppSettings hanya bisa diuji integrasi karena memegang `DbSet`.

### 2.3 Opsi

| | **A — Split CQRS (rekomendasi)** | B — Satu pola (`IApplicationDbContext` saja) | C — Semua via Repository |
|---|---|---|---|
| Write | `IUnitOfWork` + `IRepository<T>` (aggregate di-track, memanggil method domain) | `IApplicationDbContext` + `SaveChanges` | `IRepository<T>` |
| Read | `IApplicationDbContext` (read-only, `AsNoTracking`, projection) | `IApplicationDbContext` | Repository + Specification |
| Perubahan kode | Sedang: migrasi 3 handler + 2 service, hapus `SaveChanges` dari `IApplicationDbContext` | Besar: hapus UoW/Repository, ubah scaffolder `.sbn`, tulis ulang `UpdateProductCommandHandlerTests` | Sangat besar |
| Dampak scaffolder | **Minimal** (template Create/GetAll sudah sesuai) | Tinggi | Tinggi |
| Kelebihan | Selaras CQRS yang diklaim template; query tetap efisien; aggregate dilindungi | Paling sederhana | Abstraksi penuh |
| Kekurangan | Dua abstraksi tetap ada (tetapi dengan aturan jelas) | Handler sulit di-unit-test (mock `DbSet`) | Query/projection rumit, boilerplate besar |

### 2.4 Keputusan yang Direkomendasikan: Opsi A + Aturan Tertulis

| Aturan | Penjelasan |
|---|---|
| **R1** | Handler di namespace `*.Commands.*` **hanya** boleh memakai `IUnitOfWork` (+ `IRepository<T>`), **tidak boleh** menerima `IApplicationDbContext`. |
| **R2** | Handler di namespace `*.Queries.*` **hanya** boleh memakai `IApplicationDbContext`, **tidak boleh** menerima `IUnitOfWork`/`IRepository<T>`. Wajib `AsNoTracking()` + projection ke DTO. |
| **R3** | `SaveChangesAsync` hanya tersedia lewat `IUnitOfWork` (dihapus dari `IApplicationDbContext`). Satu command = satu `SaveChangesAsync`. |
| **R4** | Domain event dikumpulkan **hanya setelah save sukses** (lihat REL-01). |
| **R5** | Service Infrastructure yang menulis data memakai `IUnitOfWork` untuk menyimpan. |

Aturan ini akan **ditegakkan oleh arsitektur-test** (reflection, tanpa paket baru) agar tidak bisa dilanggar diam-diam, dan ditulis sebagai ADR di `docs/ARCHITECTURE.md`.

---

## 3. P1 — Keamanan & Koreksi Cepat

Branch: `feat/hardening-p1` · Satu commit per task (Conventional Commits).

### P1-1 · Bersihkan dependency rentan (SEC-08) — *S*
- `Infrastructure.Identity.csproj`: ganti `Microsoft.AspNetCore.Http 2.3.14` → `<FrameworkReference Include="Microsoft.AspNetCore.App" />` (hanya `CurrentUserService` yang butuh `IHttpContextAccessor`).
- `Domain.UnitTests`, `Application.UnitTests`: hapus `Microsoft.AspNetCore.Http` & `Asp.Versioning.Mvc` bila tidak dipakai (Domain test seharusnya tidak punya dependensi web sama sekali).
- `IntegrationTests`: hapus `Microsoft.AspNetCore.Http` (sudah transitif via `ProjectReference` WebAPI).
- **Verifikasi:** `dotnet list CleanArchitecture.sln package --vulnerable --include-transitive` → kosong; build tanpa `NU1902/NU1903`. Jika `Cryptography.Pkcs/Xml` masih tampil, di-pin eksplisit (dirapikan permanen di P2-2).

### P1-2 · Seeding aman (SEC-01) — *M*
- Ekstrak seeding dari `Program.cs` ke `Persistence/Identity/DatabaseSeeder` (testable).
- `Development`: perilaku saat ini (user demo).
- Non-Development: seed **role & permission saja**; admin dibuat hanya jika `Seed:Admin:Email` + `Seed:Admin:Password` tersedia (env var `Seed__Admin__*`); jika tidak, log warning dan lanjut. Password **tidak pernah** di-log.
- **Test baru:** seeder tidak membuat `admin@localhost` saat `Production`; membuat admin dari config bila tersedia.

### P1-3 · Validasi JWT secret saat startup (SEC-02) — *S*
- Gagal start (non-Development) jika `Jwt:Secret` kosong, < 32 byte, atau sama dengan placeholder bawaan.
- Pindahkan placeholder dari `appsettings.json` ke `appsettings.Development.json`; `docker-compose.yml` membaca dari `.env` (+ sediakan `.env.example`).
- **Test baru:** unit test validator (placeholder ditolak di Production, diterima di Development).

### P1-4 · Hardening Hangfire (SEC-06, SEC-07) — *M*
- Auto-create DB dipindah ke fungsi tersendiri, **terparameter**:
  ```sql
  IF DB_ID(@name) IS NULL
  BEGIN
      DECLARE @sql nvarchar(max) = N'CREATE DATABASE ' + QUOTENAME(@name);
      EXEC(@sql);
  END
  ```
  dan hanya jalan bila `Hangfire:AutoCreateDatabase = true` (default `true` di Development saja).
- Dashboard: `Hangfire:Dashboard:Enabled` (default `true` hanya di Development) dengan `Authorization = [ new LocalRequestsOnlyAuthorizationFilter() ]` eksplisit; dokumentasikan caveat reverse proxy (`UseForwardedHeaders`).
- `JobsController`: ganti `[Authorize(Roles="Admin")]` → `[HasPermission(Permissions.Jobs.Manage)]` (permission baru; Admin tetap bypass).

### P1-5 · Hentikan kebocoran error (SEC-05) + perbaiki REL-01 — *M*
- `ExceptionHandlingMiddleware`: `Details` hanya diisi di `Development` (via `IHostEnvironment`); sertakan `traceId`.
- Hapus blok `catch (Exception ex)` generik di **12 handler**; pertahankan hanya `catch (DomainException)`. Exception tak terduga mengalir ke middleware (ter-log, response generik). **Efek samping positif:** karena `next()` melempar, `DomainEventPublishingBehaviour` tidak lagi mem-publish event untuk save yang gagal → REL-01 tertutup.
- **Sinkron scaffolder:** hapus pola `catch (Exception ex) … {ex.Message}` di template `.sbn` terkait.
- **Test baru:** (a) integration: 500 di Production tidak memuat `details`; (b) unit: handler yang save-nya melempar → event **tidak** ter-publish (regression test REL-01).

### P1-6 · Rate limiting per-client + lockout (SEC-04) — *M*
- Ganti `AddFixedWindowLimiter` → `AddPolicy` dengan partisi:
  ```csharp
  options.AddPolicy("auth", ctx => RateLimitPartition.GetFixedWindowLimiter(
      partitionKey: ctx.Connection.RemoteIpAddress?.ToString() ?? "unknown",
      _ => new FixedWindowRateLimiterOptions { Window = ..., PermitLimit = ..., QueueLimit = 0 }));
  ```
  Kedua policy (`auth`, `fixed`) dipartisi per **IP**. Alasan: `UseRateLimiter()` berada *sebelum* `UseAuthentication()`, sehingga `HttpContext.User` belum terisi saat partisi ditentukan; partisi per-user baru bisa bila middleware dipindah (dicatat sebagai opsi, bukan default, karena bruteforce paling baik ditahan sebelum auth).
- Tambahkan `app.UseForwardedHeaders()` (dikonfigurasi lewat `ForwardedHeaders:*`) agar IP klien benar di belakang proxy.
- `AuthController.Login`: `CheckPasswordSignInAsync(user, password, lockoutOnFailure: true)`; atur `Lockout.MaxFailedAccessAttempts` & `DefaultLockoutTimeSpan` di `AddIdentityCore`; response `423/401` generik tanpa membocorkan status lockout.
- **Test baru:** 11 request login dari IP berbeda tidak saling memblokir; 5× password salah → akun terkunci.

### P1-7 · Idempotency aman (SEC-03) — *M*
- Cache key menjadi `idempotency:{userId|anon}:{RequestType.FullName}:{key}`.
- `HttpIdempotencyKeyAccessor` hanya mengembalikan key untuk `POST/PUT/PATCH/DELETE` (abaikan di GET/HEAD).
- Simpan **fingerprint payload** (SHA-256 JSON request); key sama + payload beda → `IdempotencyConflictException` → HTTP 422 oleh middleware.
- **In-flight lock** per key (`SemaphoreSlim` per key di `IdempotencyService`): request kedua menunggu hasil pertama, lalu dilayani dari cache (menutup race condition).
- **Test baru:** user B dengan key milik user A tidak menerima response A; request paralel dengan key sama hanya mengeksekusi handler 1×; key sama + payload beda → 422.

### P1-8 · Test & CI (temuan D1 di analisa sebelumnya) — *S*
- `Domain.UnitTests`: hapus `UnitTest1.cs`, tulis test nyata untuk `Product` (validasi `Create`, `UpdatePrice/Stock`, transisi `Activate/Deactivate`, `ProductCreatedEvent` terpancar, `ClearDomainEvents`).
- `ci.yml`: hapus `dotnet-quality: 'preview'`; jalankan **seluruh** test (`dotnet test CleanArchitecture.sln --no-build`) termasuk Integration; tambahkan gate `dotnet list package --vulnerable --include-transitive` yang gagal bila ada temuan; upload hasil `.trx`.

**Gate akhir P1:** build bersih · semua test hijau (target ≥ 64 + test baru) · `--vulnerable` kosong · smoke test template (lihat §5).

---

## 4. P2 — Maintainability & Konsistensi

Branch: `feat/hardening-p2` (dibuat setelah P1 di-merge).

### P2-1 · Terapkan keputusan Data Access (Opsi A) — *L*
1. **Tulis ADR** "Data Access Convention" di `docs/ARCHITECTURE.md` (tabel R1–R5 di §2.4 + contoh kode benar/salah).
2. Hapus `SaveChangesAsync` dari `IApplicationDbContext`.
3. Migrasi write-handler: `MarkNotificationAsRead`, `MarkAllNotificationsAsRead`, `UpdateAppSetting` → `IUnitOfWork` + `IRepository<T>` (`GetByIdAsync` / `FindAsync`). *Pra-syarat:* konfirmasi `Notification` & `AppSetting` mewarisi `BaseEntity`.
4. Migrasi `NotificationService` & `DbAppSettingsService`: baca via `IApplicationDbContext`, simpan via `IUnitOfWork`.
5. **Event hanya setelah save sukses (R4):** `ApplicationDbContext.SaveChangesAsync` meng-override untuk menangkap event dari entitas ter-track *setelah* base-save berhasil ke antrean internal; `UnitOfWork.GetAndClearDomainEvents()` men-drain antrean itu (bukan memindai `ChangeTracker`). Menjadikan REL-01 aman secara struktural, bukan bergantung pada ketiadaan `catch`.
6. `UnitOfWork`: hapus `Dispose` yang men-dispose `DbContext` & lepas `IDisposable` dari `IUnitOfWork` (REL-03).
7. **Architecture test** (reflection, di `Application.UnitTests`): handler `*.Commands.*` tidak boleh punya dependensi `IApplicationDbContext`; handler `*.Queries.*` tidak boleh punya `IUnitOfWork`/`IRepository<>`.
8. **Unit test baru** untuk 3 handler hasil migrasi (kini bisa di-mock).
9. **Scaffolder:** konfirmasi wiring `I{Entity}Repository`; jika tidak ter-register, putuskan: (i) hapus template repository kustom, atau (ii) tambahkan registrasi DI otomatis. Verifikasi template `Update/Delete` `.sbn` sudah memakai UoW.

### P2-2 · Central Package Management — *M*
- Tambah `Directory.Packages.props` (`ManagePackageVersionsCentrally=true`, **`CentralPackageTransitivePinningEnabled=true`**), pindahkan semua `Version="…"` dari 10 `.csproj`.
- Pin transitif `System.Security.Cryptography.Pkcs/Xml` ke versi aman melalui `<PackageVersion>` (menggantikan `PackageReference` eksplisit "sementara" saat ini).
- **Perbaiki `Dockerfile` (REL-02):** salin `Directory.Build.props` + `Directory.Packages.props` + `nuget.config` **sebelum** `dotnet restore`.
- Tambah `.github/dependabot.yml` (ekosistem `nuget` & `github-actions`, mingguan, grup minor/patch).
- **Verifikasi:** `docker build .` sukses; `dotnet new cleanarch` menghasilkan solusi yang restore & build (template.json tidak meng-exclude `.props`, jadi ikut terkirim ke pengguna).

### P2-3 · Hardening runtime — *M*
- OpenTelemetry `AddConsoleExporter()` (WebAPI & WebUI) hanya `IsDevelopment()`.
- `Program.cs`: `catch` di sekitar `app.Run()` → log lalu `throw` (exit code ≠ 0) (REL-04).
- `Dockerfile`: `USER app` (non-root; port 8080 tetap valid). `docker-compose.yml`: secret dari `.env`; beri komentar tegas "development only".
- `Registration:Enabled` (default `true` di template, didokumentasikan) agar self-registration dapat dimatikan (SEC-09).
- Tambah `UseHsts()` di non-Development.

### P2-4 · Dokumentasi, sinkronisasi & rilis — *S*
- `ARCHITECTURE.md`: `FluentAssertions` → `Shouldly`; `LastModifiedAt/By` → `ModifiedAt/By`; hapus blok `<details>`/mermaid yang tidak render di NuGet (sudah ditangani di README, samakan di docs bila perlu).
- `README.md`: badge test `39/39` → jumlah aktual (≥ 64); tambah bagian *Security defaults* & *Data Access Convention*.
- `CHANGELOG.md` `[1.10.0]` dengan bagian **Security**, **Changed (breaking: `IApplicationDbContext.SaveChangesAsync` dihapus)**, **Fixed**.
- **Sinkron ArchStudio** (`minimdev-clean-architecture-scaffolder`): perbarui `.sbn` terdampak (hapus `ex.Message`, selaraskan repository) dan jalankan generator ke proyek uji untuk memastikan hasil scaffold masih compile.
- Rilis: bump `Version` → `1.10.0`, `dotnet pack`, tag `v1.10.0` (+ `1.10.0` agar konsisten dengan rilis sebelumnya).

---

## 5. Urutan Eksekusi, Gate & Rollback

```mermaid
flowchart LR
    P11["P1-1 Deps"] --> P12["P1-2 Seeding"] --> P13["P1-3 JWT"] --> P14["P1-4 Hangfire"]
    P14 --> P15["P1-5 Error leak + REL-01"] --> P16["P1-6 Rate limit"] --> P17["P1-7 Idempotency"] --> P18["P1-8 Test + CI"]
    P18 --> G1{{"Gate P1"}}
    G1 --> P21["P2-1 Data access"] --> P22["P2-2 CPM + Docker"] --> P23["P2-3 Runtime"] --> P24["P2-4 Docs + Rilis"]
    P24 --> G2{{"Gate rilis"}}
```

| Gate | Syarat lulus |
|---|---|
| **G1 (akhir P1)** | `dotnet build` 0 error · semua test hijau · `package --vulnerable --include-transitive` kosong · test regresi SEC-01/03/04/05 & REL-01 ada dan hijau |
| **G2 (rilis)** | Semua G1 + arch-test hijau · `docker build` sukses · **smoke test template:** `dotnet pack` → `dotnet new install` → `dotnet new cleanarch -n Smoke.Test` → `dotnet build && dotnet test` pada hasil scaffold · scaffold ArchStudio compile |

**Rollback:** setiap task = 1 commit atomik pada branch fitur, sehingga dapat di-`git revert` per task. Tag rilis hanya dibuat setelah G2.

**Risiko utama & mitigasi**

| Risiko | Mitigasi |
|---|---|
| Menghapus `catch` generik mengubah perilaku yang mungkin diasumsikan integration test | Jalankan test setelah setiap handler; perbarui assertion bila menguji teks error lama |
| Menghapus `SaveChangesAsync` dari `IApplicationDbContext` memengaruhi kode pengguna lama | Dicatat sebagai *breaking* di CHANGELOG; versi minor karena template, bukan library |
| CPM mengubah semua `.csproj` sekaligus | Dikerjakan di commit terpisah; verifikasi `dotnet restore` + smoke test template |
| Rate-limit per-IP salah di belakang proxy | `UseForwardedHeaders` + dokumentasi konfigurasi `KnownProxies` |

---

## 6. Di Luar Cakupan (Rekomendasi Lanjutan)

- **Transactional Outbox** untuk domain event (event tidak hilang bila broker down setelah commit).
- **Idempotency & cache terdistribusi (Redis)** untuk deployment multi-instance (saat ini `IMemoryCache` per-instance).
- **Audit `TokenService`** & penyimpanan token di WebUI.
- Partisi rate-limit per-user (memindah `UseRateLimiter` setelah autentikasi) bila dibutuhkan.
