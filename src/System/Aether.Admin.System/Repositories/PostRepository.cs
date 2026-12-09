using Aether.Common.Exceptions;
using Aether.System.DTOs;
using Aether.System.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IPostRepository
{
    Task<List<CatalogDto>> PostsAsync(Guid tenantId, CancellationToken ct);
    Task<CatalogDto> SavePostAsync(Guid tenantId, Guid? id, CatalogRequest request, CancellationToken ct);
    Task DeletePostAsync(Guid tenantId, Guid id, CancellationToken ct);
}

public sealed class PostRepository(SystemDb db, ITenantRepository tenants) : IPostRepository
{
    public async Task<List<CatalogDto>> PostsAsync(Guid tenantId, CancellationToken ct)
    {
        return await db.Posts.AsNoTracking()
            .Where(p => p.TenantId == tenantId)
            .OrderBy(p => p.Name).ThenBy(p => p.Id)
            .Select(p => new CatalogDto(p.Id, p.Name, p.Code, p.Sort, p.Status, p.Version))
            .ToListAsync(ct);
    }

    public async Task<CatalogDto> SavePostAsync(Guid tenantId, Guid? id, CatalogRequest r, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);
        var resource = id ?? Guid.NewGuid();

        if (id is not null)
        {
            var affected = await db.Posts
                .Where(x => x.TenantId == tenantId && x.Id == resource && x.Version == r.Version)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(x => x.Name, r.Name)
                    .SetProperty(x => x.Code, r.Code)
                    .SetProperty(x => x.Sort, r.Sort)
                    .SetProperty(x => x.Status, r.Status)
                    .SetProperty(x => x.Version, x => x.Version + 1)
                    .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);
            if (affected == 0) throw new AppException(409, "Resource changed or does not exist; reload and retry.");
        }
        else
        {
            var newPost = new Post
            {
                Id = resource,
                TenantId = tenantId,
                Name = r.Name,
                Code = r.Code,
                Sort = r.Sort,
                Status = r.Status,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await db.Posts.AddAsync(newPost, ct);
            await db.SaveChangesAsync(ct);
        }

        await tenants.CommitTenantAsync(tenantId, tx, ct);
        return new CatalogDto(resource, r.Name, r.Code, r.Sort, r.Status, id is null ? 1 : r.Version + 1);
    }

    public async Task DeletePostAsync(Guid tenantId, Guid id, CancellationToken ct)
    {
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(tenantId, ct);
        var count = await db.Posts.Where(x => x.TenantId == tenantId && x.Id == id).ExecuteDeleteAsync(ct);
        if (count == 0) throw new AppException(404, "Resource not found.");
        await tenants.CommitTenantAsync(tenantId, tx, ct);
    }
}
