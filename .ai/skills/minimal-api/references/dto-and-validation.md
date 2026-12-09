# DTO & Validation Patterns

## 1. DTOs (`sealed record`)

From `src/Modules/Aether.Admin.Inventory/Dtos/InventoryDtos.cs`:

```csharp
public sealed record InventoryItemDto(
    Guid Id,
    string Sku,
    string Name,
    int Quantity,
    decimal UnitPrice,
    Guid DeptId,
    Guid? CreatedBy,
    bool Status,
    long Version);

public sealed record CreateInventoryItemRequest(
    string Sku,
    string Name,
    int Quantity,
    decimal UnitPrice,
    Guid DeptId);

public sealed record UpdateInventoryItemRequest(
    string Name,
    int Quantity,
    decimal UnitPrice,
    Guid DeptId,
    bool Status,
    long Version);
```

## 2. Service Validation (`Validation.*` + `AppException`)

From `src/Modules/Aether.Admin.Inventory/Services/InventoryService.cs`:

```csharp
public Task<Page<InventoryItemDto>> GetPageAsync(int page, int size, string? search, CancellationToken ct)
{
    Validation.Paging(page, size);
    if (search?.Length > 64) throw new AppException(400, "Search term too long.");
    return repository.GetPageAsync(current.Snapshot, page, size, search, ct);
}

public Task<InventoryItemDto> CreateAsync(CreateInventoryItemRequest r, CancellationToken ct)
{
    Validation.Text(r.Sku, 64, "sku");
    Validation.Text(r.Name, 100, "name");
    if (r.Quantity < 0) throw new AppException(400, "Quantity cannot be negative.");
    if (r.UnitPrice < 0) throw new AppException(400, "Price cannot be negative.");
    if (r.DeptId == Guid.Empty) throw new AppException(400, "Department is required.");
    return repository.CreateAsync(current.Snapshot, r, ct);
}
```

## 3. `ApiJsonContext.cs` Registration

In `src/Host/Aether.Admin.Api/ApiJsonContext.cs`:

```csharp
[JsonSerializable(typeof(CreateInventoryItemRequest))]
[JsonSerializable(typeof(UpdateInventoryItemRequest))]
[JsonSerializable(typeof(ApiResponse<InventoryItemDto>))]
[JsonSerializable(typeof(ApiResponse<Page<InventoryItemDto>>))]
```
