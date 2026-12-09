using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Framework.Data;
using Aether.Modules.Inventory.Dtos;
using Aether.Modules.Inventory.Entities;
using Aether.Security.Models;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.Inventory.Repositories;

public interface IInventoryRepository
{
    Task<Page<InventoryItemDto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct);
    Task<InventoryItemDto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
    Task<InventoryItemDto> CreateAsync(AuthorizationSnapshot actor, CreateInventoryItemRequest request, CancellationToken ct);
    Task<InventoryItemDto> UpdateAsync(AuthorizationSnapshot actor, Guid id, UpdateInventoryItemRequest request, CancellationToken ct);
    Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
}

public sealed class InventoryRepository(AppDbContext db) : IInventoryRepository
{
    public async Task<Page<InventoryItemDto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
    {
        var query = db.Set<InventoryItem>().AsNoTracking().ApplyDataPermission(actor);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLowerInvariant();
            query = query.Where(x => x.Sku.ToLower().Contains(lower) || x.Name.ToLower().Contains(lower));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new InventoryItemDto(
                x.Id,
                x.Sku,
                x.Name,
                x.Quantity,
                x.UnitPrice,
                x.DeptId,
                x.CreatedBy,
                x.Status,
                x.Version))
            .ToListAsync(ct);

        return new Page<InventoryItemDto>(items, total, page, size);
    }

    public async Task<InventoryItemDto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        return await db.Set<InventoryItem>().AsNoTracking()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id)
            .Select(x => new InventoryItemDto(
                x.Id,
                x.Sku,
                x.Name,
                x.Quantity,
                x.UnitPrice,
                x.DeptId,
                x.CreatedBy,
                x.Status,
                x.Version))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<InventoryItemDto> CreateAsync(AuthorizationSnapshot actor, CreateInventoryItemRequest request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var item = new InventoryItem
        {
            Id = id,
            TenantId = actor.TenantId,
            Sku = request.Sku,
            Name = request.Name,
            Quantity = request.Quantity,
            UnitPrice = request.UnitPrice,
            DeptId = request.DeptId,
            CreatedBy = actor.UserId,
            Status = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await db.Set<InventoryItem>().AddAsync(item, ct);
        await db.SaveChangesAsync(ct);

        return new InventoryItemDto(id, item.Sku, item.Name, item.Quantity, item.UnitPrice, item.DeptId, item.CreatedBy, item.Status, 1);
    }

    public async Task<InventoryItemDto> UpdateAsync(AuthorizationSnapshot actor, Guid id, UpdateInventoryItemRequest request, CancellationToken ct)
    {
        var affected = await db.Set<InventoryItem>()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id && x.Version == request.Version)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Name, request.Name)
                .SetProperty(x => x.Quantity, request.Quantity)
                .SetProperty(x => x.UnitPrice, request.UnitPrice)
                .SetProperty(x => x.DeptId, request.DeptId)
                .SetProperty(x => x.Status, request.Status)
                .SetProperty(x => x.Version, x => x.Version + 1)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);

        if (affected == 0)
        {
            throw new AppException(409, "Inventory item changed or does not exist.");
        }

        var item = await GetByIdAsync(actor, id, ct) ?? throw new AppException(404, "Inventory item not found.");
        return item;
    }

    public async Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        var count = await db.Set<InventoryItem>()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id)
            .ExecuteDeleteAsync(ct);

        if (count == 0)
        {
            throw new AppException(404, "Inventory item not found.");
        }
    }
}
