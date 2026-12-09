# Native AOT Rules

1. **Project Flags**: Every module `.csproj` MUST include:
   ```xml
   <IsAotCompatible>true</IsAotCompatible>
   <EnableTrimAnalyzer>true</EnableTrimAnalyzer>
   <EnableAotAnalyzer>true</EnableAotAnalyzer>
   <EnableRequestDelegateGenerator>true</EnableRequestDelegateGenerator>
   ```
2. **System.Text.Json Source Generation**:
   - Every Request, Response, and `ApiResponse<T>` / `ApiResponse<Page<T>>` / `ApiResponse<List<T>>` used by Minimal APIs MUST be added to `src/Host/Aether.Admin.Api/ApiJsonContext.cs` via `[JsonSerializable(typeof(...))]`.
   - Never use `JsonSerializer.Serialize(obj)` or `Deserialize<T>(json)` without passing a `JsonTypeInfo<T>` from `ApiJsonContext.Default` or `FrameworkJsonContext.Default`.
3. **EF Core Compiled Model**:
   - After any entity or `IEntityTypeConfiguration<T>` change, regenerate the compiled model:
     `dotnet ef dbcontext optimize --project src/Host/Aether.Admin.Api --output-dir Persistence/Compiled --namespace Aether.Host.Persistence.Compiled --nativeaot`
4. **LINQ & Query Constraints**:
   - Always use LINQ **method syntax** (`.Where()`, `.Select()`, `.Join()`, `.OrderBy()`), never query comprehension syntax (`from x in ...`).
   - Never build dynamic `System.Linq.Expressions.Expression` trees at runtime for unknown types or properties. Use explicit `if (...) query = query.Where(...)` branches.
   - Never use reflection (`Type.GetProperty`, `Activator.CreateInstance`, `MethodInfo.Invoke`, `dynamic`) in runtime request paths.
5. **Logging**:
   - Never log arbitrary un-destructured complex objects with `{@Obj}` in Serilog; `ScalarLogPolicy` is configured in `Program.cs` to avoid `IL2067` reflection destructuring.
6. **Honesty in Verification**:
   - Passing `dotnet build` does NOT prove Native AOT compatibility.
   - Even `dotnet publish -p:PublishAot=true` succeeding does NOT prove all runtime query shapes are AOT-safe until exercised against PostgreSQL.
   - Note: EF Core 10 Native AOT is officially experimental; `Aether.Admin.Api.csproj` sets `TreatWarningsAsErrors=false` only when `PublishAot == true` so EF/Npgsql internal trim warnings remain visible without blocking compilation.
