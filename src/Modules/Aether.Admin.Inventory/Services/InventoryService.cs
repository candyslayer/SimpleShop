using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Common.Validation;
using Aether.Modules.Inventory.Dtos;
using Aether.Modules.Inventory.Repositories;
using Aether.Security.Interfaces;

namespace Aether.Modules.Inventory.Services;

public interface IInventoryService
{
    Task<Page<InventoryItemDto>> GetPageAsync(int page, int size, string? search, CancellationToken ct);
    Task<InventoryItemDto?> GetByIdAsync(Guid id, CancellationToken ct);
    Task<InventoryItemDto> CreateAsync(CreateInventoryItemRequest request, CancellationToken ct);
    Task<InventoryItemDto> UpdateAsync(Guid id, UpdateInventoryItemRequest request, CancellationToken ct);
    Task DeleteAsync(Guid id, CancellationToken ct);
}

public sealed class InventoryService(IInventoryRepository repository, ICurrentUser current) : IInventoryService
{
    public Task<Page<InventoryItemDto>> GetPageAsync(int page, int size, string? search, CancellationToken ct)
    {
        Validation.Paging(page, size);
        if (search?.Length > 64) throw new AppException(400, "Search term too long.");
        return repository.GetPageAsync(current.Snapshot, page, size, search, ct);
    }

    public Task<InventoryItemDto?> GetByIdAsync(Guid id, CancellationToken ct)
    {
        return repository.GetByIdAsync(current.Snapshot, id, ct);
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

    public Task<InventoryItemDto> UpdateAsync(Guid id, UpdateInventoryItemRequest r, CancellationToken ct)
    {
        Validation.Text(r.Name, 100, "name");
        if (r.Quantity < 0) throw new AppException(400, "Quantity cannot be negative.");
        if (r.UnitPrice < 0) throw new AppException(400, "Price cannot be negative.");
        if (r.DeptId == Guid.Empty) throw new AppException(400, "Department is required.");
        return repository.UpdateAsync(current.Snapshot, id, r, ct);
    }

    public Task DeleteAsync(Guid id, CancellationToken ct)
    {
        return repository.DeleteAsync(current.Snapshot, id, ct);
    }
}
