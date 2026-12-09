---
name: module-architecture
description: Guide for creating and wiring a new business module under src/Modules/Aether.Admin.<Module>. Use when adding a brand-new domain module (e.g. Catalog, Orders, Products).
---

# Module Architecture Skill

## 1. Trigger & Scope

Use this skill whenever creating a new business module in `src/Modules/`.

## 2. Reference Module

Always inspect `src/Modules/Aether.Admin.Inventory/` before creating a new module. It is the canonical business module pattern.

## 3. Step-by-Step Module Creation

1. **Create Project**: `src/Modules/Aether.Admin.<Module>/Aether.Admin.<Module>.csproj`
   - Reference `../../Framework/Aether.Admin.Framework/Aether.Admin.Framework.csproj`
   - Enable `IsAotCompatible`, `EnableTrimAnalyzer`, `EnableAotAnalyzer`, `EnableRequestDelegateGenerator`.
2. **Entities (`Entities/`)**: Inherit `TenantEntity`, implement `IDataScopedEntity` if department/creator scoped.
3. **DTOs (`Dtos/`)**: `sealed record` DTOs + `Create*Request` + `Update*Request`.
4. **EF Configuration (`Configurations/`)**: `IEntityTypeConfiguration<T>` calling `BaseEntityConfiguration.Base(b, "<table>")` + `IEntityConfigurationContributor`.
5. **Permissions (`Permissions/`)**: Static permission constants (`"<module>:query"`, etc.) + `IPermissionDefinitionContributor`.
6. **Repository (`Repositories/`)**: `I<Module>Repository` + `sealed class <Module>Repository(AppDbContext db)` using `.AsNoTracking()`, `.ApplyDataPermission(actor)` (or `TenantId` filter), and static LINQ.
7. **Service (`Services/`)**: `I<Module>Service` + `sealed class <Module>Service(I<Module>Repository repo, ICurrentUser current)` using `Validation.*`.
8. **Endpoints (`Endpoints/`)**: `Map<Module>Endpoints(this IEndpointRouteBuilder app)` using `MapGroup`, `EndpointHelper`, `.RequirePermission(...)`.
9. **Module Entry (`DependencyInjection.cs`)**:
   - `Add<Module>Module(this IServiceCollection services)`
   - `Map<Module>Module(this IEndpointRouteBuilder app)`
10. **Host & Solution Wiring**:
    - Add project to `Aether.Admin.slnx` (and `Aether.Admin.sln` if maintained).
    - Add `<ProjectReference>` in `src/Host/Aether.Admin.Api/Aether.Admin.Api.csproj`.
    - Call `builder.Services.Add<Module>Module();` and `app.Map<Module>Module();` in `src/Host/Aether.Admin.Api/Program.cs`.
    - Register `new <Module>EntityConfigurationContributor()` in `src/Host/Aether.Admin.Api/AppDbContextFactory.cs`.
    - Register all DTOs in `src/Host/Aether.Admin.Api/ApiJsonContext.cs`.
    - Regenerate compiled model & migration script (`efcore-aot` skill).

## 4. Prohibitions

- Never put business code in `src/Framework/*`.
- Never create a module-specific `DbContext`.
- Never access another business module's `Repositories/` directly.
- Never use reflection/assembly scanning to auto-register modules.

## 5. Checklist

See [New Module Checklist](examples/new-module-checklist.md).
