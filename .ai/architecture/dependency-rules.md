# Dependency Rules

## 1. Allowed Project Reference Graph

```text
Aether.Admin.Api (Host)
  ├── Aether.Admin.Framework
  ├── Aether.Admin.System
  └── Aether.Admin.Inventory (and other Modules/*)

Aether.Admin.System
  └── Aether.Admin.Framework

Aether.Admin.<Module> (e.g. Aether.Admin.Inventory)
  └── Aether.Admin.Framework
  (Optional: Aether.Admin.System ONLY if tenant locking / ITenantRepository is required; prefer Framework abstractions first)

Aether.Admin.Framework
  ├── Aether.Admin.Common
  ├── Aether.Admin.Data
  └── Aether.Admin.Security

Aether.Admin.Security
  └── Aether.Admin.Common

Aether.Admin.Data
  └── Aether.Admin.Common

Aether.Admin.Common
  └── (no project references)
```

## 2. Hard Rules

1. **No Upward Dependencies**: `Common`, `Data`, `Security`, and `Framework` MUST NEVER reference `System`, `Modules/*`, or `Host`.
2. **No Circular Dependencies**: Modules MUST NEVER reference each other in a cycle.
3. **No Cross-Module Internal Repository Access**: Module A MUST NOT inject `ModuleB.Repositories.IXxxRepository`. If cross-module interaction is needed, expose a narrow service interface or shared abstraction.
4. **No Third-Party Magic Frameworks**: Do NOT add `MediatR`, `AutoMapper`, `Mapster`, `Dapper`, `FluentValidation` (unless explicitly approved), or reflection-based DI scanners (`Scrutor`).
5. **Explicit Registration Only**:
   - Every module exposes `Add<Module>Module(this IServiceCollection)` and `Map<Module>Module(this IEndpointRouteBuilder)` in `DependencyInjection.cs`.
   - `Program.cs` calls `builder.Services.Add<Module>Module()` and `app.Map<Module>Module()`.
   - `AppDbContextFactory.cs` registers `new <Module>EntityConfigurationContributor()`.
   - `ApiJsonContext.cs` registers all request/response DTO types.
