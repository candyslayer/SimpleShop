---
name: security-rbac
description: Security, JWT authentication, Security Stamp, RBAC permissions, 5-scope Data Permission, Redis cache invalidation, rate limiting, and AuditMiddleware skill for Aether.Admin.
---

# Security & RBAC Skill

## 1. Trigger & Scope

Use this skill whenever adding protected endpoints, permissions, data-scope filtering, authentication/session logic, or auditing.

## 2. Existing Security Infrastructure (Reuse, Never Reimplement)

| Component | Location | Responsibility |
|---|---|---|
| `AuthenticationRegistration` | `Aether.Admin.Security/Extensions/` | JWT Bearer (HMAC-SHA256, `MapInboundClaims=false`), `OnTokenValidated` -> `IUserSessionValidator` |
| `TokenService` | `Aether.Admin.Security/Services/` | Issues JWT with `sub`, `userId`, `tenantId`, `deptId`, `stamp`, `jti`, `roles`, `permissions` |
| `PasswordService` | `Aether.Admin.Security/Services/` | PBKDF2-SHA256, 600,000 iterations, 128-bit random salt, constant-time `FixedTimeEquals` |
| `CurrentUser` | `Aether.Admin.Security/Services/` | Scoped `ICurrentUser.Snapshot` (`AuthorizationSnapshot`), throws `AppException(401)` if unset |
| `UserSessionValidator` | `Aether.Admin.System` | Validates tenant expiry, user/dept/org status, Security Stamp, and loads `AuthorizationSnapshot` via Redis or PostgreSQL |
| `RedisAuthorizationCache` | `Aether.Admin.Framework/Caching/` | Keys: `aether:identity:{tenantId}:{userId}` (30s) and `aether:permission:{tenantId}:{permVer}:{userId}:{stamp}` (5m) |
| `PermissionFilter` | `Aether.Admin.Framework/Permissions/` | `.RequirePermission(code, administratorOnly)` endpoint filter -> 403 `ApiResponse<string>` |
| `IPermissionDefinitionContributor` | `Aether.Admin.Framework/Permissions/` | Modules register permission codes into `IPermissionRegistry` |
| `DataPermissionQueryExtensions` | `Aether.Admin.Framework/Data/` | `.ApplyDataPermission(actor)` for `IDataScopedEntity` (5 scopes: `All`, `Custom`, `Dept`, `DeptChild`, `Self`) |
| `AuditMiddleware` | `Aether.Admin.Framework/Auditing/` | Logs `/api/*` requests, masks `password/token/secret/credential/key/authorization` route values, 5s timeout |
| Rate Limiting | `Program.cs` | `"login"` fixed-window policy per peer IP (`10 req/min`) |

## 3. Mandatory Rules

1. **Permission Registration**: Define `public static class <Module>Permissions` and `IPermissionDefinitionContributor`, register as Singleton in `DependencyInjection.cs`.
2. **Endpoint Enforcement**: Every group uses `.RequireAuthorization()` and every endpoint uses `.RequirePermission(...)`.
3. **Database-Level Data Scope**: Always filter via `.ApplyDataPermission(actor)` in EF Core queries — NEVER load all rows into memory and filter in C#.
4. **Administrator-Only Actions**: Pass `administratorOnly: true` to `.RequirePermission(..., true)` or call `DataPermissionService.DemandAdministrator(actor)` for security/system configuration writes.
5. **No Secret Leakage**: Never log passwords, tokens, or secrets; never include request bodies in audit logs.

See [Security Architecture Reference](references/security-architecture.md).
