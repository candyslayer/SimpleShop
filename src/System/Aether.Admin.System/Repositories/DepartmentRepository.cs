using Aether.Common.Exceptions;
using Aether.Security.Models;
using Aether.System.Authorization;
using Aether.System.DTOs;
using Aether.System.Entities;
using Microsoft.EntityFrameworkCore;

namespace Aether.System.Repositories;

public interface IDepartmentRepository
{
    Task<List<DepartmentDto>> DepartmentsAsync(AuthorizationSnapshot actor, CancellationToken ct);
    Task<DepartmentDto> SaveDepartmentAsync(AuthorizationSnapshot actor, Guid? id, DepartmentRequest request, CancellationToken ct);
    Task DeleteDepartmentAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct);
}

public sealed class DepartmentRepository(SystemDb db, ITenantRepository tenants) : IDepartmentRepository
{
    public async Task<List<DepartmentDto>> DepartmentsAsync(AuthorizationSnapshot actor, CancellationToken ct)
    {
        if (actor.All)
        {
            return await db.Departments.AsNoTracking()
                .Where(d => d.TenantId == actor.TenantId)
                .OrderBy(d => d.Sort)
                .ThenBy(d => d.Id)
                .Select(d => new DepartmentDto(d.Id, d.Name, d.OrganizationId, d.ParentId, d.TreePath, d.LeaderId, d.Sort, d.Status, d.Version, new List<DepartmentDto>()))
                .ToListAsync(ct);
        }
        return await db.Departments.AsNoTracking()
            .Where(d => d.TenantId == actor.TenantId && (actor.DepartmentIds.Contains(d.Id) || (actor.Self && d.Id == actor.DeptId)))
            .OrderBy(d => d.Sort)
            .ThenBy(d => d.Id)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.OrganizationId, d.ParentId, d.TreePath, d.LeaderId, d.Sort, d.Status, d.Version, new List<DepartmentDto>()))
            .ToListAsync(ct);
    }

    public async Task<DepartmentDto> SaveDepartmentAsync(AuthorizationSnapshot actor, Guid? id, DepartmentRequest r, CancellationToken ct)
    {
        DataPermissionService.DemandAdministrator(actor);
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(actor.TenantId, ct);
        await tenants.ValidateOrganizationIdsAsync(actor.TenantId, [r.OrganizationId], ct);
        if (r.LeaderId is { } leader) await tenants.ValidateUserIdsAsync(actor.TenantId, [leader], ct);

        var nodes = await db.Departments.AsNoTracking()
            .Where(d => d.TenantId == actor.TenantId)
            .Select(d => new DepartmentDto(d.Id, d.Name, d.OrganizationId, d.ParentId, d.TreePath, d.LeaderId, d.Sort, d.Status, d.Version, new List<DepartmentDto>()))
            .ToListAsync(ct);

        var deptId = id ?? Guid.NewGuid();
        var original = id is null ? null : nodes.SingleOrDefault(x => x.Id == id) ?? throw new AppException(404, "Department not found.");
        var parent = r.ParentId is null ? null : nodes.SingleOrDefault(x => x.Id == r.ParentId) ?? throw new AppException(400, "Parent not found.");
        if (parent is not null && (!parent.Status || parent.OrganizationId != r.OrganizationId)) throw new AppException(400, "Parent must be active in the same organization.");
        if (original is not null && parent is not null && parent.TreePath.StartsWith(original.TreePath, StringComparison.Ordinal)) throw new AppException(409, "Department cycle detected.");
        if (original is not null && original.OrganizationId != r.OrganizationId) throw new AppException(409, "Moving between organizations is not supported.");
        var path = (parent?.TreePath ?? "/") + deptId.ToString("D") + "/";
        if (path.Length > 4000) throw new AppException(400, "Department hierarchy is too deep.");

        if (id is null)
        {
            var newDept = new Department
            {
                Id = deptId,
                TenantId = actor.TenantId,
                Name = r.Name,
                OrganizationId = r.OrganizationId,
                ParentId = r.ParentId,
                TreePath = path,
                LeaderId = r.LeaderId,
                Sort = r.Sort,
                Status = r.Status,
                Version = 1,
                CreatedAt = DateTimeOffset.UtcNow,
                UpdatedAt = DateTimeOffset.UtcNow
            };
            await db.Departments.AddAsync(newDept, ct);
            await db.SaveChangesAsync(ct);
        }
        else
        {
            var affected = await db.Departments
                .Where(d => d.TenantId == actor.TenantId && d.Id == deptId && d.Version == r.Version)
                .ExecuteUpdateAsync(s => s
                    .SetProperty(d => d.Name, r.Name)
                    .SetProperty(d => d.ParentId, r.ParentId)
                    .SetProperty(d => d.TreePath, path)
                    .SetProperty(d => d.LeaderId, r.LeaderId)
                    .SetProperty(d => d.Sort, r.Sort)
                    .SetProperty(d => d.Status, r.Status)
                    .SetProperty(d => d.Version, d => d.Version + 1)
                    .SetProperty(d => d.UpdatedAt, DateTimeOffset.UtcNow), ct);
            if (affected == 0) throw new AppException(409, "Resource changed or does not exist; reload and retry.");

            if (original!.TreePath != path)
            {
                if (nodes.Any(n => n.Id != deptId && n.TreePath.StartsWith(original.TreePath, StringComparison.Ordinal) && path.Length + n.TreePath.Length - original.TreePath.Length > 4000))
                    throw new AppException(400, "Moved subtree is too deep.");

                var oldPath = original.TreePath;
                await db.Departments
                    .Where(d => d.TenantId == actor.TenantId && d.Id != deptId && d.TreePath.StartsWith(oldPath))
                    .ExecuteUpdateAsync(s => s
                        .SetProperty(d => d.TreePath, d => path + d.TreePath.Substring(oldPath.Length))
                        .SetProperty(d => d.Version, d => d.Version + 1)
                        .SetProperty(d => d.UpdatedAt, DateTimeOffset.UtcNow), ct);
            }
        }
        await tenants.CommitTenantAsync(actor.TenantId, tx, ct);
        return new DepartmentDto(deptId, r.Name, r.OrganizationId, r.ParentId, path, r.LeaderId, r.Sort, r.Status, id is null ? 1 : r.Version + 1, []);
    }

    public async Task DeleteDepartmentAsync(AuthorizationSnapshot actor, Guid id, CancellationToken ct)
    {
        DataPermissionService.DemandAdministrator(actor);
        await using var tx = await tenants.BeginTransactionAsync(ct);
        await tenants.LockTenantAsync(actor.TenantId, ct);

        var hasChildrenOrUsers = (await db.Departments.AsNoTracking().AnyAsync(d => d.TenantId == actor.TenantId && d.ParentId == id, ct))
            || (await db.Users.AsNoTracking().AnyAsync(u => u.TenantId == actor.TenantId && u.DeptId == id, ct));

        if (hasChildrenOrUsers) throw new AppException(409, "Department still has children or users.");

        var count = await db.Departments.Where(d => d.TenantId == actor.TenantId && d.Id == id).ExecuteDeleteAsync(ct);
        if (count == 0) throw new AppException(404, "Department not found.");
        await tenants.CommitTenantAsync(actor.TenantId, tx, ct);
    }
}
