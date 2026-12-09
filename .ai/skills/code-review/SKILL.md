---
name: code-review
description: Automated and manual code review checklist for Aether.Admin covering Architecture, EF Core, Native AOT, and Security. Outputs findings classified as ERROR, WARNING, or INFO.
---

# Code Review Skill

## 1. Trigger & Scope

Run this skill as the final quality gate after generating or modifying any backend code, or when reviewing a PR.

## 2. Severity Classification

- **ERROR** (Must fix before merge/completion): Violates hard architecture, security, multi-tenancy, or AOT rules.
- **WARNING** (Requires attention / manual verification): Potential performance, concurrency, missing index, or unverified AOT query shape.
- **INFO** (Optimization suggestion): Style, naming, or minor maintainability improvement.

## 3. Review Dimensions

1. **Architecture**:
   - `[ERROR]` Any `[ApiController]` or `ControllerBase` class.
   - `[ERROR]` Any custom `DbContext` subclass outside `Aether.Admin.Data`.
   - `[ERROR]` Business logic/entities placed in `src/Framework/*`.
   - `[ERROR]` Assembly scanning (`ApplyConfigurationsFromAssembly`, `Assembly.GetTypes()`, `Scrutor`) or unapproved dependencies (`MediatR`, `AutoMapper`, `Dapper`).
   - `[ERROR]` Missing registration in `Program.cs`, `AppDbContextFactory.cs`, or `ApiJsonContext.cs`.
2. **EF Core & Database**:
   - `[ERROR]` Missing `TenantId` filter or `.ApplyDataPermission(actor)` on tenant-scoped queries/updates/deletes.
   - `[WARNING]` Missing `.AsNoTracking()` on read-only queries.
   - `[WARNING]` Missing pagination (`Skip`/`Take`) on list endpoints or missing deterministic `.ThenBy(x => x.Id)`.
   - `[WARNING]` Potential N+1 queries inside loops or missing indexes on `(TenantId, ...)` filter/unique columns.
   - `[WARNING]` Missing optimistic concurrency (`Version` check) on `UpdateAsync`.
3. **Native AOT**:
   - `[ERROR]` `JsonSerializer.Serialize/Deserialize` without `ApiJsonContext.Default` or `FrameworkJsonContext.Default`.
   - `[ERROR]` Runtime `Expression.Lambda` / `System.Dynamic.Linq` / `Type.GetProperty` / `Activator.CreateInstance`.
   - `[WARNING]` LINQ query comprehension syntax (`from x in ...`) instead of method syntax.
   - `[WARNING]` Unregenerated `Persistence/Compiled/` model after entity/configuration changes.
4. **Security & Multi-Tenancy**:
   - `[ERROR]` Endpoint missing `.RequireAuthorization()` or `.RequirePermission(...)`.
   - `[ERROR]` Accepting `TenantId` from client DTO/query/header instead of `ICurrentUser.Snapshot.TenantId`.
   - `[ERROR]` Filtering data permissions in memory after fetching all tenant rows.
   - `[ERROR]` Logging passwords, tokens, or secrets.

See [Detailed Review Checklist](references/review-checklist.md).
