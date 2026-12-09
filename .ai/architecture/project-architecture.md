# Aether.Admin Project Architecture (Ground Truth)

> **Source of Truth**: This document reflects the **actual** repository layout and implementation as of the current codebase. Note that `README.md` and `docs/modular-architecture.md` still reference legacy paths (`src/Api`, `src/Application`, `src/Domain`, `src/Infrastructure`, `src/Security`); always follow the actual `src/` structure below.

## 1. Technology Stack

| Layer | Technology | Version / Configuration |
|---|---|---|
| Runtime & SDK | .NET 10 (`net10.0`) | `Directory.Build.props`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true` |
| Web API | ASP.NET Core Minimal API | `WebApplication.CreateSlimBuilder(args)`, `EnableRequestDelegateGenerator=true`, OpenAPI |
| ORM / Data | EF Core 10 + Npgsql | `Microsoft.EntityFrameworkCore` 10.0.12, `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3 |
| Native AOT | `PublishAot=true` + EF Core Compiled Model | `AppDbContextModel.Instance` (`--nativeaot` with `[UnsafeAccessor]`), `System.Text.Json` Source Gen (`ApiJsonContext`, `FrameworkJsonContext`) |
| Cache | Redis (`StackExchange.Redis`) | Optional; falls back to authoritative PostgreSQL reads |
| Auth | JWT Bearer + PBKDF2-SHA256 | 600,000 iterations, 128-bit salt, Security Stamp + `IUserSessionValidator` |
| Observability | Serilog + OpenTelemetry | `ScalarLogPolicy` (prevents IL2067 reflection destructuring), OTLP optional |
| Testing | xUnit (`tests/UnitTests`, `tests/IntegrationTests`) + `tests/integration.ps1` | HTTP-level + unit/integration suites |

## 2. Actual Repository Structure

```text
Aether.Admin/
├── Aether.Admin.slnx / Aether.Admin.sln
├── Directory.Build.props
├── deploy/init.sql
├── docs/
├── src/
│   ├── Framework/
│   │   ├── Aether.Admin.Common/        # ApiResponse<T>, Page<T>, AppException, Validation, TreeHelper
│   │   ├── Aether.Admin.Data/          # AppDbContext, TenantEntity, BaseEntityConfiguration, IEntityConfigurationContributor, IDataScopedEntity
│   │   ├── Aether.Admin.Security/      # JwtSettings, AuthorizationSnapshot, ICurrentUser, IUserSessionValidator, PasswordService, TokenService
│   │   └── Aether.Admin.Framework/     # EndpointHelper, PermissionFilter, DataPermissionQueryExtensions, ExceptionMiddleware, AuditMiddleware, AuthorizationCache, FrameworkJsonContext
│   ├── System/
│   │   └── Aether.Admin.System/        # Core identity, tenant, org, dept, post, role, menu, permission, audit module
│   ├── Modules/
│   │   └── Aether.Admin.Inventory/     # Reference business module (Entities, Dtos, Configurations, Permissions, Repositories, Services, Endpoints, DependencyInjection)
│   └── Host/
│       └── Aether.Admin.Api/           # Program.cs, ApiJsonContext.cs, AppDbContextFactory.cs, HealthChecks.cs, Persistence/Compiled/
├── tools/
│   └── DbAdmin/                        # CLI for create-database, apply-sql, bootstrap
├── tests/
│   ├── UnitTests/
│   ├── IntegrationTests/
│   └── integration.ps1
└── web/                                # Vue 3 + Ant Design Vue frontend
```

## 3. Request & Data Flow

```text
HTTP Request
  -> SerilogRequestLogging
  -> AuditMiddleware (records /api routes, masks sensitive keys, 5s timeout)
  -> ExceptionMiddleware (maps AppException / BadHttpRequestException / PostgresException 23505/23503/23514 -> ApiResponse<string>)
  -> Authentication (JWT Bearer + OnTokenValidated -> IUserSessionValidator -> Redis/DB check)
  -> Authorization & RateLimiter ("login" fixed window)
  -> Minimal API Endpoint (MapGroup + .RequirePermission(...))
  -> Service (Input validation via Validation.*, ICurrentUser.Snapshot)
  -> Repository (AppDbContext / SystemDb, AsNoTracking, ApplyDataPermission, ExecuteUpdateAsync / ExecuteDeleteAsync)
  -> PostgreSQL
```

## 4. Key Architectural Patterns

1. **Zero Controllers, Zero Assembly Scanning**: All endpoints use Minimal API extension methods (`Map*Endpoints()`), registered explicitly in `DependencyInjection.cs` and `Program.cs`.
2. **Contributor Pattern for Cross-Cutting Extension**:
   - Entity Configurations: Modules implement `IEntityConfigurationContributor` and register as Singleton in DI **and** in `AppDbContextFactory.cs` (for `dotnet ef` design-time).
   - Permissions: Modules implement `IPermissionDefinitionContributor` and register as Singleton in DI; `IPermissionRegistry` aggregates them.
3. **Unified Single `AppDbContext`**: All modules share `AppDbContext` via `db.Set<TEntity>()` (or `SystemDb` typed wrapper in `Aether.Admin.System`). Modules never create their own `DbContext`.
4. **Native AOT First**:
   - Every DTO/Request/Response serialized by Minimal APIs or `HttpResults` MUST be registered in `ApiJsonContext` (`[JsonSerializable(typeof(...))]`).
   - EF Core model is precompiled into `src/Host/Aether.Admin.Api/Persistence/Compiled/` via `dotnet ef dbcontext optimize`.
