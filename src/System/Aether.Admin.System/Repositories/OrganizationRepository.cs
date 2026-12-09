using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Aether.System.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IOrganizationRepository
{
    Task<List<CatalogDto>> OrganizationsAsync(Guid tenantId, CancellationToken ct);
    Task<CatalogDto> SaveOrganizationAsync(Guid tenantId, Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeleteOrganizationAsync(Guid tenantId, Guid id, CancellationToken ct);
}

public sealed class OrganizationRepository(SystemDb db, ITenantRepository tenants) : IOrganizationRepository
{
    public async Task<List<CatalogDto>> OrganizationsAsync(Guid tenantId, CancellationToken ct)
    {
        return await db.Organizations.AsNoTracking()
            .Where(o => o.TenantId == tenantId)
            .OrderBy(o => o.Name).ThenBy(o => o.Id)
            .Select(o => new CatalogDto(o.Id, o.Name, o.Code, 0, o.Status, o.Version))
            .ToListAsync(ct);
    }

    public async Task<CatalogDto> SaveOrganizationAsync(Guid tenantId, Guid? id, CatalogRequest r, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);
        var resource = id ?? Guid.NewGuid();

        if (id is not null)
        {
            var affected = await db.Organizations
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
            var newOrg = new Organization
            {
                Id = resource,
                TenantId = tenantId,
                Name = r.Name,
                Code = r.Code,
                Status = r.Status,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await db.Organizations.AddAsync(newOrg, ct);
            await db.SaveChangesAsync(ct);
        }

        await tenants.CommitTenantAsync(tenantId, tx, ct);
        return new CatalogDto(resource, r.Name, r.Code, 0, r.Status, id is null ? 1 : r.Version + 1);
    }

    public async Task DeleteOrganizationAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);
        var count = await db.Organizations.Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (count == 0) throw new AppException(404, "Resource not found.");
        await tenants.CommitTenantAsync(tenantId, tx, ct);
    }
}
