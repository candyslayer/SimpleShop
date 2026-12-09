---
name: testing
description: Testing standards for Aether.Admin using xUnit (tests/UnitTests, tests/IntegrationTests) and HTTP integration script (tests/integration.ps1).
---

# Testing Skill

## 1. Trigger & Scope

Use this skill whenever writing or running unit tests, integration tests, or HTTP verification scripts.

## 2. Existing Test Architecture

- **Test Framework**: xUnit (`tests/UnitTests/UnitTests.csproj`, `tests/IntegrationTests/IntegrationTests.csproj`).
- **UnitTests (`tests/UnitTests/`)**:
  - `ValidationTests.cs`: `Validation.Text`, `Validation.Ids`, `Validation.Paging`
  - `DataPermissionTests.cs`: `DataPermissionEvaluator` (all 5 scopes + cross-tenant denial + `DemandDepartment` / `DemandAdministrator`)
  - `AuthorizationTests.cs`: `TokenService`, `PasswordService`
  - `TreeTests.cs`: `TreeHelper`
  - `TenantTests.cs`, `InventoryTests.cs`
- **IntegrationTests (`tests/IntegrationTests/`)**:
  - `InventoryIntegrationTests.cs`, `DepartmentTests.cs`, `RoleTests.cs`, `TenantIsolationTests.cs`, `AuditTests.cs`, `UserTests.cs`
  - Note: Currently `UserTests.cs` has a pre-existing `CS7036` compile error due to `UserService` adding `IAuthorizationCache` without updating `UserTests.cs`.
- **HTTP End-to-End (`tests/integration.ps1`)**:
  - Runs against a live API + PostgreSQL + Redis (used in `.github/workflows/verify.yml` against the Native AOT binary).

## 3. Mandatory Test Coverage for New Modules

1. **Service & Validation Tests**: Happy path CRUD, paging bounds, invalid text/negative values throwing `AppException(400, ...)`.
2. **Tenant Isolation Tests**: Tenant A's actor (even `ADMIN` with `All=true`) cannot read, update, or delete Tenant B's records.
3. **Data Permission Tests**: Verify `All`, `Custom`, `Dept`, `DeptChild`, `Self`, and empty-scope denial.
4. **Concurrency & DB Constraints**: Verify stale `Version` throws `AppException(409, ...)`; when PostgreSQL is available, verify unique index (`23505`) and FK constraints (`23503`) via `integration.ps1` or real `AppDbContext`.
5. **No Fake Substitutes for DB Tests**: In-memory mocks (`Mock*Repository`) are acceptable for fast Service unit tests (`InventoryIntegrationTests`), but do NOT claim they verify PostgreSQL SQL translation, composite FKs, or Native AOT behavior.

See [Test Conventions](references/test-conventions.md).
