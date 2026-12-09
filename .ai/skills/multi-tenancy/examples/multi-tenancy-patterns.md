# Multi-Tenancy Code Examples

## 1. Composite Foreign Key in Entity Configuration

From `src/System/Aether.Admin.System/Configurations/SystemConfigurations.cs`:

```csharp
b.HasOne<Tenant>().WithMany().HasForeignKey(x => x.TenantId).OnDelete(DeleteBehavior.Restrict);
b.HasOne<Department>().WithMany()
    .HasForeignKey(x => new { x.TenantId, x.DeptId })
    .HasPrincipalKey(x => new { x.TenantId, x.Id })
    .OnDelete(DeleteBehavior.Restrict);
```

## 2. Tenant-Scoped Create (`InventoryRepository.cs`)

```csharp
var item = new InventoryItem
{
    Id = Guid.NewGuid(),
    TenantId = actor.TenantId, // ALWAYS from actor, NEVER from request
    DeptId = request.DeptId,
    CreatedBy = actor.UserId,
    Version = 1,
    CreatedAt = DateTimeOffset.UtcNow,
    UpdatedAt = DateTimeOffset.UtcNow
};
```

## 3. Validating Foreign Key Belongs to Current Tenant

```csharp
var exists = await db.Set<ProductCategory>().AsNoTracking()
    .AnyAsync(c => c.TenantId == actor.TenantId && c.Id == request.CategoryId && c.Status, ct);
if (!exists)
    throw new AppException(400, "Category is inactive, missing, or belongs to another tenant.");
```

## 4. Tenant-Locked Transaction (`UserRepository.cs`)

```csharp
await using var tx = await tenants.BeginTransactionAsync(ct);
await tenants.LockTenantAsync(actor.TenantId, ct);
await tenants.ValidateDepartmentIdsAsync(actor.TenantId, [r.DeptId], ct);
// ... perform writes ...
await tenants.CommitTenantAsync(actor.TenantId, tx, ct);
```
