# Security & Multi-Tenancy Rules

1. **Never Trust Client TenantId**:
   - NEVER accept `TenantId` from request DTOs, query strings, or headers.
   - ALWAYS derive `TenantId` and `UserId` from `ICurrentUser.Snapshot` (`AuthorizationSnapshot` validated on every request by `IUserSessionValidator`).
2. **Mandatory Tenant & Data Scope Filtering**:
   - Every query on a `TenantEntity` MUST filter by `x.TenantId == actor.TenantId`.
   - Every query/update/delete on an `IDataScopedEntity` MUST call `.ApplyDataPermission(actor)` from `Aether.Framework.Data.DataPermissionQueryExtensions`.
   - `ALL` data scope NEVER bypasses tenant isolation.
3. **Endpoint Authorization**:
   - All business route groups MUST call `.RequireAuthorization()`.
   - Every endpoint MUST call `.RequirePermission(MyPermissions.Xxx)` (and `administratorOnly: true` for tenant-admin-only operations).
   - Register all permission codes via `IPermissionDefinitionContributor` in `DependencyInjection.cs`.
4. **Sensitive Data & Auditing**:
   - Never log passwords, tokens, secrets, or keys. `AuditMiddleware` automatically masks route keys containing `password`, `token`, `secret`, `credential`, `key`, `authorization`.
   - Never bypass `ExceptionMiddleware` or leak raw stack traces / SQL details to clients.
5. **Cross-Entity References**:
   - When referencing `DeptId`, `RoleIds`, `PostIds`, etc., validate that referenced IDs belong to `actor.TenantId` and are active (e.g., via `ITenantRepository.ValidateDepartmentIdsAsync` or composite FK / tenant-scoped query).
