---
name: efcore-aot
description: EF Core 10 + Npgsql 10 + Native AOT development skill for Aether.Admin. Use when creating entities, IEntityTypeConfiguration, repositories, LINQ queries, transactions, compiled models, or JSON Source Generation.
---

# EF Core 10 & Native AOT Skill

## 1. Current Project Stack & Configuration

- **EF Core**: `Microsoft.EntityFrameworkCore` 10.0.12, `Microsoft.EntityFrameworkCore.Relational` 10.0.12
- **Provider**: `Npgsql.EntityFrameworkCore.PostgreSQL` 10.0.3
- **Single DbContext**: `Aether.Data.Context.AppDbContext` (in `src/Framework/Aether.Admin.Data/Context/AppDbContext.cs`)
- **Compiled Model**: `src/Host/Aether.Admin.Api/Persistence/Compiled/AppDbContextModel.cs` (`Aether.Host.Persistence.Compiled.AppDbContextModel.Instance`), generated with `--nativeaot` (`[UnsafeAccessor]`).
- **Interceptors**: `Directory.Build.props` configures `<InterceptorsNamespaces>$(InterceptorsNamespaces);Microsoft.EntityFrameworkCore.GeneratedInterceptors</InterceptorsNamespaces>` with manual stages (`EFScaffoldModelStage=manual`, `EFPrecompileQueriesStage=manual`).
- **AOT Diagnostics Reality**: EF Core 10 Native AOT is officially **experimental**. `Aether.Admin.Api.csproj` sets `<TreatWarningsAsErrors>false</TreatWarningsAsErrors>` ONLY under `Condition="'$(PublishAot)' == 'true'"` so internal EF Core / Npgsql trimming diagnostics remain visible as warnings without failing native compilation.

## 2. Entity Rules

1. **Inherit `TenantEntity`** (`Aether.Data.Entities.TenantEntity`):
   - Provides `Id`, `TenantId`, `CreatedAt`, `UpdatedAt`, `Version`.
2. **Implement `IDataScopedEntity`** (`Aether.Data.Interfaces.IDataScopedEntity`) if the entity is subject to department/creator data permissions:
   - Requires `Guid DeptId` and `Guid? CreatedBy`.
3. **Naming**: `PascalCase` class/properties; database table/column names use `snake_case` (e.g. `inv_item`, `unit_price`, `dept_id`).

## 3. Entity Configuration Rules (`IEntityTypeConfiguration<T>`)

1. Always implement `IEntityTypeConfiguration<T>` explicitly — never rely on implicit conventions for keys, lengths, precision, or indexes.
2. Always call `BaseEntityConfiguration.Base(b, "<table_name>");` first — it maps `id` (`ValueGeneratedNever()`), alternate key `(tenant_id, id)`, `created_at`, `updated_at`, and `version` (`IsConcurrencyToken()`).
3. Explicitly set `.HasColumnName(...)`, `.HasMaxLength(...)` on strings, `.HasPrecision(18, 2)` on decimals, and `.HasIndex(x => new { x.TenantId, ... })`.
4. Register configurations via `IEntityConfigurationContributor` in both:
   - `<Module>/DependencyInjection.cs` (`services.AddSingleton<IEntityConfigurationContributor, ...>()`)
   - `src/Host/Aether.Admin.Api/AppDbContextFactory.cs` (for `dotnet ef` design-time)

## 4. DbContext & Repository Rules

1. **NEVER** create a new `DbContext` in a module. Inject `AppDbContext` and use `db.Set<TEntity>()`.
2. **Read Queries**: Always use `.AsNoTracking()`, `.ApplyDataPermission(actor)` (for `IDataScopedEntity`) or `.Where(x => x.TenantId == actor.TenantId)`, and project directly to DTOs with `.Select(x => new MyDto(...))`.
3. **Writes & Optimistic Concurrency**:
   - Single-entity update: `ExecuteUpdateAsync` with `x.Id == id && x.Version == request.Version` and `.SetProperty(x => x.Version, x => x.Version + 1)`; throw `AppException(409, ...)` if `affected == 0`.
   - Multi-table / tenant-locked writes: `await using var tx = await db.Database.BeginTransactionAsync(ct);` (or `ITenantRepository.BeginTransactionAsync` + `LockTenantAsync` + `SaveChangesAsync` + `CommitTenantAsync`).

## 5. LINQ & Native AOT Safety

See [LINQ & AOT Guidelines](references/linq-aot-guidelines.md) for what is safe, what is risky, and how to replace dynamic queries.

## 6. Post-Change Regeneration & Verification

Whenever you add or modify an entity or `IEntityTypeConfiguration`:

```powershell
# 1. Add migration
dotnet ef migrations add <Name> --project src/Host/Aether.Admin.Api --output-dir Persistence/Migrations
# 2. Regenerate Native AOT compiled model
dotnet ef dbcontext optimize --project src/Host/Aether.Admin.Api --output-dir Persistence/Compiled --namespace Aether.Host.Persistence.Compiled --nativeaot
# 3. Regenerate idempotent SQL script
dotnet ef migrations script --project src/Host/Aether.Admin.Api --idempotent --output deploy/init.sql
```

## 7. Real Code Examples

See [EF Core AOT CRUD Examples](examples/efcore-aot-crud.md).
