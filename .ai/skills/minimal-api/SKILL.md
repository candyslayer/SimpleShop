---
name: minimal-api
description: Standards for building ASP.NET Core Minimal API endpoints in Aether.Admin. Use whenever creating or modifying HTTP endpoints, DTOs, route groups, parameter binding, OpenAPI tags, or ApiResponse<T> wrappers.
---

# Minimal API Development Skill

## 1. Trigger & Scope

Use this skill when adding or modifying endpoints under `src/Modules/*/Endpoints/` or `src/System/Aether.Admin.System/Endpoints/`.

## 2. Core Rules

1. **No Controllers**: Never use `[ApiController]`, `ControllerBase`, or `AddControllers()`.
2. **Static Extension Class**: Define `public static class <Module>Endpoints` with `public static IEndpointRouteBuilder Map<Module>Endpoints(this IEndpointRouteBuilder app)`.
3. **Route Grouping**: Use `var group = app.MapGroup("/api/<resource>").WithTags("<Tag>").RequireAuthorization();` (kebab-case or lowercase plural resource names: `/api/inventory`, `/api/users`, `/api/depts`, `/api/roles`).
4. **Unified Response Envelope**:
   - All endpoints return `ApiResponse<T>` (`code: 0` for success) using `EndpointHelper` (`using static Aether.Framework.Endpoints.EndpointHelper;`):
     - `Ok(data)` -> `TypedResults.Ok(new ApiResponse<T>(0, "OK", data))`
     - `Done()` -> `TypedResults.Ok(new ApiResponse<string>(0, "OK", "OK"))`
     - `TypedResults.Created("/api/<resource>", new ApiResponse<TDto>(0, "Created", data))`
     - `Results<Ok<ApiResponse<TDto>>, NotFound>` when returning 404 for missing single item (`GetByIdAsync`).
5. **Authorization**:
   - Every endpoint MUST chain `.RequirePermission("<module>:<action>")` (or `administratorOnly: true` for admin-only endpoints).
6. **Thin Endpoints**:
   - Endpoints only bind parameters (`[FromBody]` inferred, route `{id:guid}`, query `int page = 1, int size = 20, string? search = null`), pass `CancellationToken ct`, and delegate to `I<Module>Service`.
   - Never inject `AppDbContext` or repositories directly into endpoints.
7. **Validation & Errors**:
   - Validation runs in the Service layer via `Aether.Common.Validation.Validation` (`Text`, `Ids`, `Paging`) and throws `AppException(status, message)`.
   - `ExceptionMiddleware` automatically catches `AppException` and `PostgresException` (`23505` -> 409, `23503` -> 409, `23514` -> 400) and serializes `ApiResponse<string>`.
8. **AOT JSON Registration**:
   - Every Request DTO, Response DTO, `ApiResponse<TDto>`, `ApiResponse<Page<TDto>>`, `ApiResponse<List<TDto>>` MUST be added to `src/Host/Aether.Admin.Api/ApiJsonContext.cs`.
9. **Module Csproj Flag**:
   - Ensure `<EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>` is set in the module `.csproj` so Minimal API request delegates are source-generated at compile time.

## 3. Examples & References

- See [InventoryEndpoints Example](examples/inventory-endpoints.md) for real GET/POST/PUT/DELETE, paging, `TypedResults`, and permission examples.
- See [DTO & Validation Patterns](references/dto-and-validation.md).
