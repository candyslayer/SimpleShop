# AGENTS.md — Aether.Admin AI Development Guide

## 1. Project Overview

**Aether.Admin** is a lightweight, Native AOT-ready **Modular Monolith** enterprise admin framework built on **.NET 10**, **ASP.NET Core Minimal API**, **EF Core 10**, **PostgreSQL**, **Redis**, **JWT (Security Stamp)**, **RBAC + 5-Scope Data Permission**, and **Unified Auditing**.

## 2. Actual Repository Structure

> **Important**: `README.md` and `docs/modular-architecture.md` reference legacy paths (`src/Api`, `src/Application`, etc.). Always use the **actual** layout below:

- `src/Framework/Aether.Admin.Common` — `ApiResponse<T>`, `Page<T>`, `AppException`, `Validation`, `TreeHelper`
- `src/Framework/Aether.Admin.Data` — `AppDbContext`, `TenantEntity`, `BaseEntityConfiguration`, `IEntityConfigurationContributor`, `IDataScopedEntity`
- `src/Framework/Aether.Admin.Security` — `JwtSettings`, `AuthorizationSnapshot`, `ICurrentUser`, `IUserSessionValidator`, `PasswordService`, `TokenService`
- `src/Framework/Aether.Admin.Framework` — `EndpointHelper`, `PermissionFilter`, `DataPermissionQueryExtensions`, `ExceptionMiddleware`, `AuditMiddleware`, `AuthorizationCache`, `FrameworkJsonContext`
- `src/System/Aether.Admin.System` — Core platform module (Users, Roles, Menus, Depts, Orgs, Posts, Tenants, AuditLogs, Auth, `SystemDb`)
- `src/Modules/Aether.Admin.<Module>` — Business modules (canonical reference: `src/Modules/Aether.Admin.Inventory`)
- `src/Host/Aether.Admin.Api` — Composition root (`Program.cs`, `ApiJsonContext.cs`, `AppDbContextFactory.cs`, `Persistence/Compiled/`)
- `tests/UnitTests`, `tests/IntegrationTests`, `tests/integration.ps1` — Test suites
- `tools/DbAdmin` — Database CLI (`create-database`, `apply-sql`, `bootstrap`)

## 3. Core Architecture Rules

1. **Inspect Existing Code First**: Before writing any code, inspect `src/Modules/Aether.Admin.Inventory` (for business modules) or `src/System/Aether.Admin.System`.
2. **Minimal API Only — No Controllers**: Never create `[ApiController]` or `ControllerBase`. Use `MapGroup`, `EndpointHelper` (`Ok`, `Done`), `ApiResponse<T>`, and `.RequirePermission(...)`.
3. **Unified `AppDbContext` & EF Core Native AOT**:
   - Never create a separate `DbContext` per module. Use `AppDbContext` (`db.Set<T>()`).
   - Register `IEntityTypeConfiguration<T>` via `IEntityConfigurationContributor` in both `DependencyInjection.cs` and `AppDbContextFactory.cs`.
   - Use LINQ **method syntax** only, `.AsNoTracking()` for reads, explicit `if`/`switch` branches (no runtime `Expression.Lambda` / dynamic LINQ), and `ExecuteUpdateAsync` / `ExecuteDeleteAsync` with `Version` concurrency checks.
   - Register all request/response DTOs in `src/Host/Aether.Admin.Api/ApiJsonContext.cs`.
   - Regenerate `Persistence/Compiled/` (`dotnet ef dbcontext optimize --nativeaot`) and `deploy/init.sql` after entity/configuration changes.
4. **Module Boundaries**:
   - Never put business code in `src/Framework/*`.
   - Never use assembly scanning (`ApplyConfigurationsFromAssembly`, `Scrutor`) or introduce `MediatR`, `AutoMapper`, `Dapper`.
   - Wire new modules explicitly in `Aether.Admin.slnx`, `Aether.Admin.Api.csproj`, `Program.cs`, `AppDbContextFactory.cs`, and `ApiJsonContext.cs`.
5. **Security & Multi-Tenancy**:
   - Never trust client-supplied `TenantId`; always use `ICurrentUser.Snapshot.TenantId`.
   - Every tenant entity inherits `TenantEntity`; data-scoped entities implement `IDataScopedEntity` and use `.ApplyDataPermission(actor)`.
   - Every business route group calls `.RequireAuthorization()` and every endpoint calls `.RequirePermission(...)`.

## 4. Skill Selection Guide (Progressive Loading)

Single source of truth: `.ai/skills/`. Read `.ai/skills/aether-admin/SKILL.md` first, then load only the skills needed for your task:

- **Master Entry & Workflow**: `.ai/skills/aether-admin/SKILL.md`
- **Minimal API Endpoints & DTOs**: `.ai/skills/minimal-api/SKILL.md`
- **EF Core 10, Compiled Model & Native AOT**: `.ai/skills/efcore-aot/SKILL.md`
- **New Business Module**: `.ai/skills/module-architecture/SKILL.md`
- **RBAC, JWT, Permissions & Audit**: `.ai/skills/security-rbac/SKILL.md`
- **Multi-Tenancy & Tenant Locking**: `.ai/skills/multi-tenancy/SKILL.md`
- **Unit & Integration Testing**: `.ai/skills/testing/SKILL.md`
- **Pre-Merge Self-Review**: `.ai/skills/code-review/SKILL.md`

## 5. Verification Commands

```powershell
# 1. Architecture & AOT rule checks
pwsh -File scripts/ai-validation/check-architecture.ps1
pwsh -File scripts/ai-validation/check-aot-rules.ps1

# 2. Build & Test
dotnet build Aether.Admin.slnx
dotnet test tests/UnitTests/UnitTests.csproj

# 3. Full validation including Native AOT publish
pwsh -File scripts/ai-validation/validate-aot.ps1
```
