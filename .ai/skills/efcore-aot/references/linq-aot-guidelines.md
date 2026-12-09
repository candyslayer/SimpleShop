# LINQ & Native AOT Guidelines for EF Core 10

## 1. Safe Patterns (Use These)

| Pattern | Why It Is Safe | Example |
|---|---|---|
| **LINQ Method Syntax** | Fully analyzable by EF Core & AOT tooling | `query.Where(x => x.Status).OrderByDescending(x => x.CreatedAt).ThenBy(x => x.Id)` |
| **Conditional Static Branches** | Static expression trees, zero runtime `Expression.Lambda` construction | `if (!string.IsNullOrWhiteSpace(search)) { var lower = search.ToLowerInvariant(); query = query.Where(x => x.Name.ToLower().Contains(lower)); }` |
| **Explicit Switch Sorting** | Deterministic compile-time member expressions | `query = sortBy switch { "name" => desc ? query.OrderByDescending(x => x.Name) : query.OrderBy(x => x.Name), _ => query.OrderByDescending(x => x.CreatedAt) };` |
| **Static DTO Projection** | No runtime reflection/AutoMapper needed | `.Select(x => new ItemDto(x.Id, x.Name, ...))` |
| **Explicit `Join` / `GroupJoin`** | Static typed joins (see `IdentityRepository.cs`) | `.Join(db.Set<Category>().AsNoTracking(), p => p.CategoryId, c => c.Id, (p, c) => ...)` |
| **`ExecuteUpdateAsync` / `ExecuteDeleteAsync`** | Set-based SQL without change tracker overhead | `await db.Set<Item>().ApplyDataPermission(actor).Where(x => x.Id == id && x.Version == v).ExecuteUpdateAsync(...)` |
| **`ExecuteSqlInterpolatedAsync`** | Parameterized PostgreSQL-specific SQL (e.g. `FOR UPDATE`, `tree_path` prefix updates) | `await db.Database.ExecuteSqlInterpolatedAsync($"SELECT 1 FROM sys_tenant WHERE id={tenantId} FOR UPDATE", ct)` |

## 2. Risky / Forbidden Patterns

| Pattern | Risk | Replacement |
|---|---|---|
| LINQ Query Comprehension (`from x in ... select x`) | Unsupported by EF Core precompiled query tooling | Rewrite using method syntax (`.Where().Select()`) |
| `System.Dynamic.Linq.Dynamic` or runtime `Expression.Property(param, propName)` | Reflection / dynamic code generation breaks AOT trimming | Explicit `if` branches or `switch` on known filter/sort keys |
| `Type.GetProperty` / `Activator.CreateInstance` / `AutoMapper` | Reflection fails or gets trimmed under `PublishAot=true` | Direct `new Dto(...)` constructor / object initializer |
| `ApplyConfigurationsFromAssembly(...)` | Assembly scanning is forbidden and AOT-unsafe | Explicit `IEntityConfigurationContributor` |
| `JsonSerializer.Serialize(obj)` without `JsonTypeInfo` | Reflection-based serialization fails in AOT | Pass `ApiJsonContext.Default.<Type>` or `FrameworkJsonContext.Default.<Type>` |
| Lazy Loading (`UseLazyLoadingProxies`) | Dynamic proxy generation is incompatible with Native AOT | Explicit `.Join(...)` or `.Select(...)` projections |

## 3. Verification Boundary

- Compiling with `dotnet build` only checks C# types and basic analyzers (`EnableTrimAnalyzer`, `EnableAotAnalyzer`).
- `dotnet publish src/Host/Aether.Admin.Api -c Release -p:PublishAot=true` verifies IL trimming and native compilation, **not** every runtime LINQ translation path.
- Always verify complex queries against a real PostgreSQL instance (via `integration.ps1` or integration tests) before declaring them production-ready.
