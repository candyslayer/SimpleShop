---
name: aether-admin
description: Master entry skill for Aether.Admin (.NET 10, Minimal API, EF Core 10, PostgreSQL, Native AOT, Modular Monolith). Read this skill FIRST for any backend development, bugfix, refactoring, or review task in Aether.Admin.
---

# Aether.Admin Master Development Skill

## 1. Trigger & Purpose

Load this skill whenever you are asked to **add, modify, debug, or review** backend code in `Aether.Admin`. It orients you to the real codebase and routes you to the exact specialist skills needed.

## 2. Technology Stack

- **.NET 10** (`net10.0`, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`)
- **ASP.NET Core Minimal API** (`WebApplication.CreateSlimBuilder`, `EnableRequestDelegateGenerator=true`, OpenAPI)
- **EF Core 10** (`10.0.12`) + **Npgsql** (`10.0.3`) + **PostgreSQL**
- **Native AOT** (`PublishAot=true`, EF Core `--nativeaot` Compiled Model, `System.Text.Json` Source Generation)
- **Modular Monolith** with explicit DI (`DependencyInjection.cs`) and zero assembly scanning
- **Multi-Tenancy + RBAC + 5-Scope Data Permission + JWT Security Stamp + AuditMiddleware**

## 3. Repository Directory Map (Ground Truth)

| Path | Role | Allowed Contents |
|---|---|---|
| `src/Framework/Aether.Admin.Common` | Shared primitives | `ApiResponse<T>`, `Page<T>`, `AppException`, `Validation`, `TreeHelper` |
| `src/Framework/Aether.Admin.Data` | EF Core core | `AppDbContext`, `TenantEntity`, `BaseEntityConfiguration`, `IEntityConfigurationContributor`, `IDataScopedEntity` |
| `src/Framework/Aether.Admin.Security` | Auth primitives | `JwtSettings`, `AuthorizationSnapshot`, `ICurrentUser`, `IUserSessionValidator`, `PasswordService`, `TokenService` |
| `src/Framework/Aether.Admin.Framework` | Web & cross-cutting | `EndpointHelper`, `PermissionFilter`, `DataPermissionQueryExtensions`, `ExceptionMiddleware`, `AuditMiddleware`, `AuthorizationCache`, `FrameworkJsonContext` |
| `src/System/Aether.Admin.System` | Core admin module | Users, Roles, Menus, Depts, Orgs, Posts, Tenants, AuditLogs, Auth, `SystemDb` |
| `src/Modules/Aether.Admin.<Module>` | Business modules | Self-contained modules (reference: `Aether.Admin.Inventory`) |
| `src/Host/Aether.Admin.Api` | Composition root | `Program.cs`, `ApiJsonContext.cs`, `AppDbContextFactory.cs`, `Persistence/Compiled/` |
| `tests/UnitTests` & `tests/IntegrationTests` | Test suites | xUnit unit & integration tests + `tests/integration.ps1` |
| `tools/DbAdmin` | DB CLI | `create-database`, `apply-sql`, `bootstrap` |

> **Warning**: `README.md` and `docs/modular-architecture.md` mention legacy paths (`src/Api`, `src/Application`, etc.). Always use the actual `src/Framework`, `src/System`, `src/Modules`, `src/Host` layout above.

## 4. Mandatory AI Development Workflow

1. **Understand Requirement**: Identify target module(s), entities, endpoints, permissions, and tenant/data-scope requirements.
2. **Inspect Existing Code**: Read `src/Modules/Aether.Admin.Inventory` (business module reference) or `src/System/Aether.Admin.System` before writing any code.
3. **Load Specialist Skills** (progressive disclosure):
   - New or modified Minimal API endpoints -> read `.ai/skills/minimal-api/SKILL.md`
   - Entities, `IEntityTypeConfiguration`, LINQ queries, JSON Source Gen, AOT -> read `.ai/skills/efcore-aot/SKILL.md`
   - New business module under `src/Modules/` -> read `.ai/skills/module-architecture/SKILL.md`
   - Permissions, RBAC, data scopes, JWT, audit -> read `.ai/skills/security-rbac/SKILL.md`
   - Tenant isolation, `TenantEntity`, `ITenantRepository`, locking -> read `.ai/skills/multi-tenancy/SKILL.md`
   - Unit / integration tests -> read `.ai/skills/testing/SKILL.md`
   - Self-review before completion -> read `.ai/skills/code-review/SKILL.md`
4. **Determine Scope & Plan**: List exact files to create/edit, including `Program.cs`, `ApiJsonContext.cs`, `AppDbContextFactory.cs`, and `Aether.Admin.slnx` if adding a module.
5. **Generate Code**: Follow `.ai/templates/` and `.ai/rules/`.
6. **Run Architecture & AOT Checks**:
   - `pwsh -File scripts/ai-validation/check-architecture.ps1`
   - `pwsh -File scripts/ai-validation/check-aot-rules.ps1`
7. **Build & Test**:
   - `dotnet build Aether.Admin.slnx`
   - `dotnet test tests/UnitTests/UnitTests.csproj` (and `IntegrationTests` when applicable)
8. **Native AOT Verification** (when entities/DTOs/queries/dependencies change):
   - `pwsh -File scripts/ai-validation/validate-aot.ps1`
9. **Output Modification Report**: Summarize changed files, verification results, and any AOT/DB migration steps required.

## 5. Strict Prohibitions

- **NEVER** create MVC Controllers (`[ApiController]`, `ControllerBase`).
- **NEVER** add unapproved NuGet packages (`MediatR`, `AutoMapper`, `Dapper`, `Scrutor`, etc.).
- **NEVER** put business code in `src/Framework/*`.
- **NEVER** create a second `DbContext` per module; use `AppDbContext`.
- **NEVER** trust client-supplied `TenantId`; always use `ICurrentUser.Snapshot.TenantId`.
- **NEVER** bypass `.RequirePermission(...)` or `.ApplyDataPermission(actor)`.
- **NEVER** claim Native AOT compatibility without running AOT checks and `PublishAot=true` (and noting runtime DB verification boundaries).

## 6. Reference Index

- [Project Architecture](../../architecture/project-architecture.md)
- [Module Boundaries](../../architecture/module-boundaries.md)
- [Dependency Rules](../../architecture/dependency-rules.md)
- [Skill Routing Table](references/skill-routing.md)
