namespace Aether.Modules.Inventory.Dtos;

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
