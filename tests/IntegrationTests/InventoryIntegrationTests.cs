using Aether.Common.DTOs;
using Aether.Modules.Inventory.Dtos;
using Aether.Modules.Inventory.Entities;
using Aether.Modules.Inventory.Repositories;
using Aether.Modules.Inventory.Services;
using Aether.Security.Models;
using Aether.Security.Services;

namespace Aether.IntegrationTests;

public class InventoryIntegrationTests
{
    private sealed class MockInventoryRepository : IInventoryRepository
    {
        public readonly List<InventoryItem> Items = [];

        public Task<Page<InventoryItemDto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
        {
            var query = Items.Where(i => i.TenantId == actor.TenantId);
            if (!string.IsNullOrWhiteSpace(search))
            {
                query = query.Where(i => i.Sku.Contains(search, StringComparison.OrdinalIgnoreCase) || i.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
            }
            var list = query.Select(i => new InventoryItemDto(i.Id, i.Sku, i.Name, i.Quantity, i.UnitPrice, i.DeptId, i.CreatedBy, i.Status, i.Version)).ToList();
            return Task.FromResult(new Page<InventoryItemDto>(list, list.Count, page, size));
        }

        public Task<InventoryItemDto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id);
            return Task.FromResult(item is null ? null : new InventoryItemDto(item.Id, item.Sku, item.Name, item.Quantity, item.UnitPrice, item.DeptId, item.CreatedBy, item.Status, item.Version));
        }

        public Task<InventoryItemDto> CreateAsync(AuthorizationSnapshot actor, CreateInventoryItemRequest request, CancellationToken ct)
        {
            var item = new InventoryItem
            {
                Id = Guid.NewGuid(),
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
            Items.Add(item);
            return Task.FromResult(new InventoryItemDto(item.Id, item.Sku, item.Name, item.Quantity, item.UnitPrice, item.DeptId, item.CreatedBy, item.Status, 1));
        }

        public Task<InventoryItemDto> UpdateAsync(AuthorizationSnapshot actor, Guid id, UpdateInventoryItemRequest request, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id);
            if (item is null) throw new InvalidOperationException("Not found");
            item.Name = request.Name;
            item.Quantity = request.Quantity;
            item.UnitPrice = request.UnitPrice;
            item.DeptId = request.DeptId;
            item.Status = request.Status;
            item.Version++;
            return Task.FromResult(new InventoryItemDto(item.Id, item.Sku, item.Name, item.Quantity, item.UnitPrice, item.DeptId, item.CreatedBy, item.Status, item.Version));
        }

        public Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
        {
            var item = Items.FirstOrDefault(i => i.TenantId == actor.TenantId && i.Id == id);
            if (item is not null)
            {
                Items.Remove(item);
            }
            return Task.CompletedTask;
        }
    }

    [Fact]
    public async Task InventoryService_CreateAndGet_WorksCorrectly()
    {
        var repo = new MockInventoryRepository();
        var current = new CurrentUser();
        var tenantId = Guid.NewGuid();
        var deptId = Guid.NewGuid();
        current.Set(new AuthorizationSnapshot(Guid.NewGuid(), tenantId, deptId, true, ["ADMIN"], ["*"], true, false, []));
        var service = new InventoryService(repo, current);

        var request = new CreateInventoryItemRequest("SKU-1001", "Keyboard", 50, 99.99m, deptId);
        var created = await service.CreateAsync(request, CancellationToken.None);

        Assert.NotNull(created);
        Assert.Equal("SKU-1001", created.Sku);
        Assert.Equal("Keyboard", created.Name);

        var page = await service.GetPageAsync(1, 10, "SKU", CancellationToken.None);
        Assert.Equal(1, page.Total);
        Assert.Equal("Keyboard", page.Items[0].Name);
    }
}
