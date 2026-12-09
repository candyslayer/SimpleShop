using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Aether.System.Entities;
using Aether.System.Enums;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IRoleRepository
{
    Task<List<CatalogDto>> RolesAsync(Guid tenantId, CancellationToken ct);
    Task<CatalogDto> SaveRoleAsync(Guid tenantId, Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeleteRoleAsync(Guid tenantId, Guid id, CancellationToken ct);
}

public sealed class RoleRepository(SystemDb db, ITenantRepository tenants) : IRoleRepository
{
    public async Task<List<CatalogDto>> RolesAsync(Guid tenantId, CancellationToken ct)
    {
        return await db.Roles.AsNoTracking()
            .Where(r => r.TenantId == tenantId)
            .OrderBy(r => r.Name).ThenBy(r => r.Id)
            .Select(r => new CatalogDto(r.Id, r.Name, r.Code, 0, r.Status, r.Version))
            .ToListAsync(ct);
    }

    public async Task<CatalogDto> SaveRoleAsync(Guid tenantId, Guid? id, CatalogRequest r, CancellationToken ct)
    {
        if (r.Code.Equals("ADMIN", StringComparison.OrdinalIgnoreCase))
            throw new AppException(409, "ADMIN is reserved.");

        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);
        var resource = id ?? Guid.NewGuid();

        if (id is not null)
        {
            var isSys = await db.Roles.AsNoTracking().AnyAsync(x => x.TenantId == tenantId && x.Id == resource && x.Type == RoleType.System, ct);
            if (isSys) throw new AppException(409, "System role is immutable.");

            var affected = await db.Roles
                .Where(x => x.TenantId == tenantId && x.Id == resource && x.Version == r.Version)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Name, r.Name)
                    .SetProperty(x => x.Code, r.Code)
                    .SetProperty(x => x.Status, r.Status)
                    .SetProperty(x => x.Version, x => x.Version + 1)
                    .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
            if (affected == 0) throw new AppException(409, "Resource changed or does not exist; reload and retry.");
        }
        else
        {
            var newRole = new Role
            {
                Id = resource,
                TenantId = tenantId,
                Name = r.Name,
                Code = r.Code,
                Type = RoleType.Custom,
                Status = r.Status,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            var defaultScope = new DataScope
            {
                Id = Guid.NewGuid(),
                TenantId = tenantId,
                RoleId = resource,
                ScopeType = DataScopeType.Self,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await db.Roles.AddAsync(newRole, ct);
            await db.DataScopes.AddAsync(defaultScope, ct);
            await db.SaveChangesAsync(ct);
        }

        await tenants.CommitTenantAsync(tenantId, tx, ct);
        return new CatalogDto(resource, r.Name, r.Code, 0, r.Status, id is null ? 1 : r.Version + 1);
    }

    public async Task DeleteRoleAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);

        var isSys = await db.Roles.AsNoTracking().AnyAsync(x => x.TenantId == tenantId && x.Id == id && x.Type == RoleType.System, ct);
        if (isSys) throw new AppException(409, "System role is immutable.");

        var count = await db.Roles.Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (count == 0) throw new AppException(404, "Resource not found.");
        await tenants.CommitTenantAsync(tenantId, tx, ct);
    }
}
