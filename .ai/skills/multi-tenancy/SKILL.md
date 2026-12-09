---
name: multi-tenancy
description: Multi-tenancy isolation, TenantEntity, composite keys, ITenantRepository locking, cross-tenant reference validation, and tenant-scoped caching in Aether.Admin.
---

# Multi-Tenancy Skill

## 1. Trigger & Scope

Use this skill whenever designing tenant-owned tables, writing queries/mutations, validating foreign references (`DeptId`, `CategoryId`, etc.), or testing tenant isolation.

## 2. Core Mechanisms in Aether.Admin

1. **Authoritative Tenant Context**:
   - `actor.TenantId` comes strictly from `ICurrentUser.Snapshot` (validated JWT + DB `UserSessionValidator`).
   - NEVER accept `TenantId` from client DTOs, query parameters, or HTTP headers.
2. **Base Entity & Composite Alternate Key**:
   - Inherit `TenantEntity` (`Id`, `TenantId`, `CreatedAt`, `UpdatedAt`, `Version`).
   - `BaseEntityConfiguration.Base(b, "table")` configures PK `Id` AND alternate key `HasAlternateKey(x => new { x.TenantId, x.Id })` so child tables can enforce composite `(tenant_id, parent_id)` foreign keys.
3. **Mandatory Query Isolation**:
   - For `IDataScopedEntity`: `.ApplyDataPermission(actor)` automatically applies `x.TenantId == actor.TenantId` first (even when `actor.All` is `true`).
   - For non-`IDataScopedEntity` `TenantEntity`: explicitly add `.Where(x => x.TenantId == actor.TenantId)` to every `Select`, `ExecuteUpdateAsync`, and `ExecuteDeleteAsync`.
4. **Tenant Row Locking & Permission Version (`ITenantRepository`)**:
   - Administrative/hierarchy writes (users, roles, depts, permissions) use `ITenantRepository.BeginTransactionAsync`, `LockTenantAsync(tenantId, ct)` (`ExecuteUpdateAsync` row lock on `sys_tenant`), and `CommitTenantAsync(tenantId, tx, ct)` (increments `PermissionVersion` to invalidate Redis permission snapshots).
5. **Cross-Tenant Reference Validation**:
   - Before writing a foreign key ID (e.g. `DeptId`, `CategoryId`), verify that the target row exists with `x.TenantId == actor.TenantId` (and `x.Status == true` if applicable).
6. **Cache Isolation**:
   - Every Redis key MUST include `tenantId` (e.g. `aether:permission:{TenantId}:{PermissionVersion}:{UserId}:{SecurityStamp}`).

See [Multi-Tenancy Patterns & Examples](examples/multi-tenancy-patterns.md).
