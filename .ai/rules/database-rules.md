# Database & EF Core Rules

1. **Entity Base Class**:
   - All tenant-owned entities MUST inherit `TenantEntity` (`Id`, `TenantId`, `CreatedAt`, `UpdatedAt`, `Version`).
   - Entities subject to department/creator data scopes MUST also implement `IDataScopedEntity` (`TenantId`, `DeptId`, `CreatedBy`).
2. **Explicit Fluent Configuration (`IEntityTypeConfiguration<T>`)**:
   - Call `BaseEntityConfiguration.Base(b, "<table_name>");` which configures PK `id` (`ValueGeneratedNever()`), alternate key `(tenant_id, id)`, `created_at`, `updated_at`, and concurrency token `version`.
   - Explicitly configure column names (`snake_case`), `.HasMaxLength(...)`, `.HasPrecision(...)`, indexes, unique constraints (`new { x.TenantId, x.Code }`), and composite FKs where applicable.
   - Register each configuration in a module `IEntityConfigurationContributor`.
3. **Read Queries**:
   - Always use `.AsNoTracking()` for read-only queries.
   - Always project directly to DTOs (`.Select(x => new MyDto(...))`) or anonymous types before materialization.
   - Always include pagination (`Validation.Paging(page, size)` + `.Skip((page - 1) * size).Take(size)`) for list endpoints.
   - Always add a deterministic tie-breaker in `.OrderBy(...)` (e.g., `.OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)`).
4. **Writes & Concurrency**:
   - Use `ExecuteUpdateAsync` with `x.Version == request.Version` and `SetProperty(x => x.Version, x => x.Version + 1)` for optimistic concurrency, throwing `AppException(409, ...)` when `affected == 0`.
   - Or use explicit `BeginTransactionAsync` + `ITenantRepository.LockTenantAsync` + `SaveChangesAsync` + `CommitTenantAsync` for multi-table/hierarchy/permission writes.
5. **Migrations**:
   - Never run automatic migrations on API startup.
   - Regenerate migrations and `deploy/init.sql` via `dotnet ef migrations` & `dotnet ef migrations script --idempotent --output deploy/init.sql`.
