# Coding Rules

1. **Target Framework & Language**: .NET 10 (`net10.0`), C# 13/14 features, `Nullable=enable`, `ImplicitUsings=enable`, `TreatWarningsAsErrors=true`. Zero compiler warnings allowed in standard `dotnet build`.
2. **Primary Constructors & Sealed Types**:
   - Prefer `public sealed class MyService(IMyRepository repository, ICurrentUser current) : IMyService` (matches `InventoryService`, `InventoryRepository`, `UserRepository`).
   - Prefer `public sealed record` for DTOs and Request/Response models (`InventoryDtos.cs`, `SystemDTOs.cs`).
   - Prefer `public sealed class` for entities, configurations, and contributors unless inheritance is explicitly required.
3. **Namespaces**:
   - Framework: `Aether.Common.*`, `Aether.Data.*`, `Aether.Security.*`, `Aether.Framework.*`
   - System: `Aether.System.*`
   - Business Modules: `Aether.Modules.<Module>.*`
   - Host: `Aether.Host`
4. **Validation**:
   - Use `Aether.Common.Validation.Validation` (`Validation.Text`, `Validation.Ids`, `Validation.Paging`) and `AppException(status, message)` for business/validation errors.
5. **CancellationToken**:
   - Every async endpoint, service, and repository method MUST accept and propagate `CancellationToken ct`.
6. **No Reflection / Dynamic Mapping**:
   - Map entities to DTOs explicitly via `new MyDto(...)` or `.Select(x => new MyDto(...))` projections.
