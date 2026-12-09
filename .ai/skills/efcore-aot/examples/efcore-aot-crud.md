# Real EF Core + Native AOT Code Examples

All examples below are grounded in `Aether.Admin.Inventory`, `Aether.Admin.System`, and `Aether.Admin.Api`.

## 1. Entity (`TenantEntity` + `IDataScopedEntity`)

```csharp
using Aether.Data.Entities;
using Aether.Data.Interfaces;

namespace Aether.Modules.Inventory.Entities;

public sealed class InventoryItem : TenantEntity, IDataScopedEntity
{
    public string Sku { get; set; } = "";
    public string Name { get; set; } = "";
    public int Quantity { get; set; }
    public decimal UnitPrice { get; set; }
    public Guid DeptId { get; set; }
    public Guid? CreatedBy { get; set; }
    public bool Status { get; set; } = true;
}
```

## 2. Entity Configuration + Contributor

```csharp
public sealed class InventoryItemConfiguration : IEntityTypeConfiguration<InventoryItem>
{
    public void Configure(EntityTypeBuilder<InventoryItem> b)
    {
        BaseEntityConfiguration.Base(b, "inv_item");
        b.Property(x => x.Sku).HasColumnName("sku").HasMaxLength(64);
        b.Property(x => x.Name).HasColumnName("name").HasMaxLength(100);
        b.Property(x => x.Quantity).HasColumnName("quantity");
        b.Property(x => x.UnitPrice).HasColumnName("unit_price").HasPrecision(18, 2);
        b.Property(x => x.DeptId).HasColumnName("dept_id");
        b.Property(x => x.CreatedBy).HasColumnName("created_by");
        b.Property(x => x.Status).HasColumnName("status");
        b.HasIndex(x => new { x.TenantId, x.Sku }).IsUnique();
    }
}

public sealed class InventoryEntityConfigurationContributor : IEntityConfigurationContributor
{
    public void Configure(ModelBuilder b) => b.ApplyConfiguration(new InventoryItemConfiguration());
}
```

## 3. Conditional Filtering & Paging (`InventoryRepository.GetPageAsync`)

```csharp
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
        x.Id, x.Sku, x.Name, x.Quantity, x.UnitPrice,
        x.DeptId, x.CreatedBy, x.Status, x.Version))
    .ToListAsync(ct);

return new Page<InventoryItemDto>(items, total, page, size);
```

## 4. Optimistic Concurrency Update & Delete

```csharp
var affected = await db.Set<InventoryItem>()
    .ApplyDataPermission(actor)
    .Where(x => x.Id == id && x.Version == request.Version)
    .ExecuteUpdateAsync(s => s
        .SetProperty(x => x.Name, request.Name)
        .SetProperty(x => x.Version, x => x.Version + 1)
        .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);

if (affected == 0)
    throw new AppException(409, "Inventory item changed or does not exist.");
```

## 5. JSON Source Generator (`ApiJsonContext.cs`)

```csharp
[JsonSerializable(typeof(CreateInventoryItemRequest))]
[JsonSerializable(typeof(UpdateInventoryItemRequest))]
[JsonSerializable(typeof(ApiResponse<InventoryItemDto>))]
[JsonSerializable(typeof(ApiResponse<Page<InventoryItemDto>>))]
[JsonSourceGenerationOptions(PropertyNamingPolicy = JsonKnownNamingPolicy.CamelCase)]
internal partial class ApiJsonContext : JsonSerializerContext;
```
