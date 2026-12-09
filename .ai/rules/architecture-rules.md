# Architecture Rules

1. **Minimal API Only**: NEVER create MVC Controllers (`[ApiController]`, `ControllerBase`, `Controller`). Use static extension methods (`Map<Module>Endpoints`) with `app.MapGroup("/api/...")`.
2. **Unified `AppDbContext`**: NEVER create a new `DbContext` subclass in any module. Always inject `AppDbContext` and use `db.Set<TEntity>()` (or `SystemDb` inside `Aether.Admin.System`).
3. **Explicit DI & Endpoint Registration**:
   - Register module services, repositories, `IEntityConfigurationContributor`, and `IPermissionDefinitionContributor` in `DependencyInjection.cs` (`Add<Module>Module`).
   - Map module endpoints in `DependencyInjection.cs` (`Map<Module>Module`).
   - Call both in `src/Host/Aether.Admin.Api/Program.cs`.
   - Register `IEntityConfigurationContributor` in `src/Host/Aether.Admin.Api/AppDbContextFactory.cs`.
4. **Framework Purity**: NEVER place business entities, business DTOs, or domain-specific logic in `src/Framework/*`.
5. **No Assembly Scanning**: NEVER use `ApplyConfigurationsFromAssembly`, `Scrutor`, `Assembly.GetTypes()`, or reflection-based route/service discovery.
6. **Consistent Response Wrapper**: Use `ApiResponse<T>` (`code: 0` for success) via `EndpointHelper.Ok(...)`, `EndpointHelper.Done()`, or `TypedResults.Created(..., new ApiResponse<T>(0, "Created", data))`.
