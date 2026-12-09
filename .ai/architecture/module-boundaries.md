# Module Boundaries

## 1. Layer Responsibilities

| Layer | Project(s) | What Belongs Here | What Is Strictly Forbidden |
|---|---|---|---|
| **Framework** | `Aether.Admin.Common`, `Aether.Admin.Data`, `Aether.Admin.Security`, `Aether.Admin.Framework` | Generic DTOs (`ApiResponse<T>`, `Page<T>`), base entities (`TenantEntity`), `AppDbContext`, auth/JWT primitives, generic `ApplyDataPermission`, `EndpointHelper`, `ExceptionMiddleware`, `AuditMiddleware`, `PermissionFilter` | Any business-specific entities, tables, routes, or references to `System` or `Modules/*` |
| **System** | `Aether.Admin.System` | Core platform: Tenants, Organizations, Departments, Posts, Users, Roles, Menus, DataScopes, AuditLogs, Login/Auth, `ITenantRepository` | Business domain logic (e.g., inventory, products, orders) |
| **Modules** | `src/Modules/Aether.Admin.<Module>` | Self-contained business domains (e.g., `Aether.Admin.Inventory`). Contains `Entities/`, `Dtos/`, `Configurations/`, `Permissions/`, `Repositories/`, `Services/`, `Endpoints/`, `DependencyInjection.cs` | Creating a separate `DbContext`, referencing another business module's internal `Repositories/` directly, MVC Controllers |
| **Host** | `src/Host/Aether.Admin.Api` | Composition root (`Program.cs`), `ApiJsonContext.cs`, `AppDbContextFactory.cs`, `Persistence/Compiled/`, `HealthChecks.cs`, `appsettings*.json` | Business logic, domain entities, repository implementations |
| **Tests** | `tests/UnitTests`, `tests/IntegrationTests` | Unit tests, integration tests, `integration.ps1` | Production code |

## 2. Standard Business Module Anatomy (`src/Modules/Aether.Admin.<Module>`)

Modeled directly after `src/Modules/Aether.Admin.Inventory`:

```text
src/Modules/Aether.Admin.<Module>/
├── Aether.Admin.<Module>.csproj        # References Aether.Admin.Framework; IsAotCompatible=true, EnableRequestDelegateGenerator=true
├── DependencyInjection.cs              # Add<Module>Module() & Map<Module>Module()
├── Entities/<Entity>.cs                # Inherits TenantEntity, optionally implements IDataScopedEntity
├── Dtos/<Module>Dtos.cs                # sealed record DTOs & Create/Update requests
├── Configurations/<Module>Configuration.cs  # IEntityTypeConfiguration<T> + IEntityConfigurationContributor
├── Permissions/<Module>Permissions.cs  # static class <Module>Permissions + IPermissionDefinitionContributor
├── Repositories/<Module>Repository.cs  # I<Module>Repository + sealed class <Module>Repository(AppDbContext db)
├── Services/<Module>Service.cs         # I<Module>Service + sealed class <Module>Service(I<Module>Repository repo, ICurrentUser current)
└── Endpoints/<Module>Endpoints.cs      # public static IEndpointRouteBuilder Map<Module>Endpoints(...)
```
