using Aether.Common.DTOs;
using Aether.Common.Exceptions;
using Aether.Data.Context;
using Aether.Framework.Data;
using Aether.Modules.__Module__.Dtos;
using Aether.Modules.__Module__.Entities;
using Aether.Security.Models;
using Microsoft.EntityFrameworkCore;

namespace Aether.Modules.__Module__.Repositories;

public interface I__Entity__Repository
{
    Task<Page<__Entity__Dto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct);
    Task<__Entity__Dto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
    Task<__Entity__Dto> CreateAsync(AuthorizationSnapshot actor, Create__Entity__Request request, CancellationToken ct);
    Task<__Entity__Dto> UpdateAsync(AuthorizationSnapshot actor, Guid id, Update__Entity__Request request, CancellationToken ct);
    Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
}

public sealed class __Entity__Repository(AppDbContext db) : I__Entity__Repository
{
    public async Task<Page<__Entity__Dto>> GetPageAsync(AuthorizationSnapshot actor, int page, int size, string? search, CancellationToken ct)
    {
        var query = db.Set<__Entity__>().AsNoTracking().ApplyDataPermission(actor);

        if (!string.IsNullOrWhiteSpace(search))
        {
            var lower = search.ToLowerInvariant();
            query = query.Where(x => x.Code.ToLower().Contains(lower) || x.Name.ToLower().Contains(lower));
        }

        var total = await query.CountAsync(ct);
        var items = await query
            .OrderByDescending(x => x.CreatedAt)
            .ThenBy(x => x.Id)
            .Skip((page - 1) * size)
            .Take(size)
            .Select(x => new __Entity__Dto(
                x.Id,
                x.Code,
                x.Name,
                x.DeptId,
                x.CreatedBy,
                x.Status,
                x.Version))
            .ToListAsync(ct);

        return new Page<__Entity__Dto>(items, total, page, size);
    }

    public async Task<__Entity__Dto?> GetByIdAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        return await db.Set<__Entity__>().AsNoTracking()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id)
            .Select(x => new __Entity__Dto(
                x.Id,
                x.Code,
                x.Name,
                x.DeptId,
                x.CreatedBy,
                x.Status,
                x.Version))
            .SingleOrDefaultAsync(ct);
    }

    public async Task<__Entity__Dto> CreateAsync(AuthorizationSnapshot actor, Create__Entity__Request request, CancellationToken ct)
    {
        var id = Guid.NewGuid();
        var item = new __Entity__
        {
            Id = id,
            TenantId = actor.TenantId,
            Code = request.Code,
            Name = request.Name,
            DeptId = request.DeptId,
            CreatedBy = actor.UserId,
            Status = true,
            Version = 1,
            CreatedAt = DateTimeOffset.UtcNow,
            UpdatedAt = DateTimeOffset.UtcNow
        };

        await db.Set<__Entity__>().AddAsync(item, ct);
        await db.SaveChangesAsync(ct);

        return new __Entity__Dto(id, item.Code, item.Name, item.DeptId, item.CreatedBy, item.Status, 1);
    }

    public async Task<__Entity__Dto> UpdateAsync(AuthorizationSnapshot actor, Guid id, Update__Entity__Request request, CancellationToken ct)
    {
        var affected = await db.Set<__Entity__>()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id && x.Version == request.Version)
            .ExecuteUpdateAsync(s => s
                .SetProperty(x => x.Name, request.Name)
                .SetProperty(x => x.DeptId, request.DeptId)
                .SetProperty(x => x.Status, request.Status)
                .SetProperty(x => x.Version, x => x.Version + 1)
                .SetProperty(x => x.UpdatedAt, DateTimeOffset.UtcNow), ct);

        if (affected == 0)
        {
            throw new AppException(409, "__Entity__ changed or does not exist.");
        }

        return await GetByIdAsync(actor, id, ct) ?? throw new AppException(404, "__Entity__ not found.");
    }

    public async Task DeleteAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        var count = await db.Set<__Entity__>()
            .ApplyDataPermission(actor)
            .Where(x => x.Id == id)
            .ExecuteDeleteAsync(ct);

        if (count == 0)
        {
            throw new AppException(404, "__Entity__ not found.");
        }
    }
}
